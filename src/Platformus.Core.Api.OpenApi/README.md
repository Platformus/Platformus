# Platformus.Core.Api.OpenApi

Describes the Platformus core API in the OpenAPI documents of the app: the access token and API key authentication,
the tags, the filter parameters, and the paging headers. The app adds the document itself, so it chooses its name, its
address, and who can get it.

```csharp
builder.Services.AddOpenApi(options => options.AddPlatformusCoreApi());

// ...

app.MapOpenApi();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
