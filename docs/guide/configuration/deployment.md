# Deployment

A Platformus application is an ordinary ASP.NET Core one: it’s published and hosted the same way, on a server, in a
container, or in a cloud (Azure App Service, AWS, any VPS). The admin panel is a Blazor WebAssembly app served by it.

## Publishing

```console
dotnet publish MyWebsite/MyWebsite.csproj -c Release -o publish
```

The output has the server and the files of the admin panel (it’s referenced by the server project), so one folder is
deployed.

## Before the first deployment

| Setting | Why |
|---|---|
| `ConnectionStrings:Default` | The database of the production |
| `AccessTokenGenerator:ServerKey` | Signs the tokens, the previews, the private files, and the resized images. At least 32 bytes, secret, and the same on all the servers |
| `FileStorage:BaseUrl` | The public URL of the files, e.g. `https://www.example.com/files` |
| `FileStorage:RootPath` | A persistent directory (e.g. a mounted volume), or the bucket of the remote storage |
| `Account:Url` | The URL of the admin panel the account emails lead to |
| `Installation:Administrator` | The first administrator (change the password after the first login) |
| `Smtp:*` | The emails of the accounts and the forms |

Keep the secrets (the server key, the passwords, the keys of the storage) in the environment variables or a key vault,
not in `appsettings.json`. The environment variables use `__` for the sections:

```console
AccessTokenGenerator__ServerKey=...
ConnectionStrings__Default=Server=...;Database=...
```

## Docker

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish MyWebsite/MyWebsite.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
VOLUME /app/files
ENTRYPOINT ["dotnet", "MyWebsite.dll"]
```

The files (`FileStorage:RootPath`) are in a volume, so they survive the new versions of the container, or in a remote
storage.

## Behind a reverse proxy

Behind nginx, a load balancer, or a container platform, the application gets the scheme and the address of the client
from the proxy headers:

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options => {
  options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
  options.KnownIPNetworks.Clear();
  options.KnownProxies.Clear();
});

// ...

app.UseForwardedHeaders();
```

> [!WARNING]
> Clearing the known proxies trusts the headers of any client. Do it only if the application can’t be reached bypassing
> the proxy, otherwise add the address of the proxy to `KnownProxies`.

Set the upload limit of the proxy (e.g. `client_max_body_size` of nginx) to at least `FileStorage:MaxFileSize`.

## The admin panel

The admin panel is served at `/admin` (`Admin:Path`). It’s `/` for an application that is the admin panel only (e.g.
the backend of a mobile app):

```json
"Admin": {
  "Path": "/"
}
```

The admin panel can’t be shown in a frame of another site, and it uses the API of the same site with the HttpOnly
cookies.

## Several servers

The application runs on several servers (or instances) if they share:

- **the database**, and reload the configurations by an interval (see [Configurations](configurations.md#changes));
- **the files**: a remote storage (S3, Azure Blob) or a shared volume (see [Storage](../files/storage.md));
- **the server key**, so a token issued by one server is valid on the others.

The caches of the pages and the API are in the memory of each server, and a change clears the caches of the server that
made it. The others show the new content when their caches expire (`Website:CacheExpiration` and
`ContentCacheOptions.Expiration`, 10 minutes by default), so set them shorter if needed. The output cache of the pages
can also be shared by the servers, in Redis (`AddStackExchangeRedisOutputCache` of ASP.NET Core), then a change clears
it for all of them. The webhooks are sent by the server that made the change.

## See also

- [Settings reference](settings.md)
- [Database](database.md#migrations), the migrations
- [Common problems](../troubleshooting/common-problems.md)
