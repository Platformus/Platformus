# Caching responses

The GET responses of the content are cached on the server and have the ETags. The cache is cleared by the
[events](../events/events.md) of the changes, so a client gets the new content by its next request.

## The ETags

```http
GET /api/v1/objects/posts?fields=title
```

```http
HTTP/1.1 200 OK
Cache-Control: no-cache
ETag: "6dd57d61e570faeee083da8742c5a3d4"
Vary: Authorization, Accept-Language
```

`no-cache` means that a client can keep the response, but asks the server before using it. The browsers do it
themselves, and other clients send the ETag back:

```http
GET /api/v1/objects/posts?fields=title
If-None-Match: "6dd57d61e570faeee083da8742c5a3d4"
```

```http
HTTP/1.1 304 Not Modified
```

The responses to the users who are logged in are `private`, so the proxies and the CDNs don’t keep them.

## What is cached

| Path | What it is |
|---|---|
| `/api/v1/objects` | The objects, in the lists, by the IDs, and by the URLs |
| `/api/v1/menus`, `/api/v1/menu-items` | The menus |
| `/api/v1/forms`, `/api/v1/fields`, `/api/v1/field-options` | The forms |
| `/api/v1/classes`, `/api/v1/members` | The data model |
| `/api/v1/cultures` | The cultures |

A response is cached by its path, parameters, and culture, separately for the anonymous users and for each set of the
permissions. So the drafts of the editors are never shown to the visitors. The responses with the previews or the tokens
of the private files aren’t cached.

## Options

```csharp
builder.Services.Configure<ContentCacheOptions>(options => {
  options.Expiration = TimeSpan.FromMinutes(30);
  options.CachedPaths.Add("/api/v1/products");
});
```

| Option | Default | What it does |
|---|---|---|
| `IsEnabled` | `true` | Turns the cache and the ETags off |
| `CachedPaths` | See above | The paths that are cached, with the nested ones |
| `Expiration` | 10 minutes | The longest time a response is cached: a safety net for the changes made bypassing the services |
| `SizeLimit` | 64 MB | The total size of the cached responses. The least used ones are removed first |
| `MaxResponseSize` | 1 MB | The larger responses have the ETags, but aren’t kept on the server |

> [!IMPORTANT]
> Add the path of your own entity only if its service publishes the events (see
> [Entities](../extending/entities.md#events)), otherwise the clients get the old data until it expires. Don’t add the
> data that depends on the user (e.g. their orders): the users with the same permissions share the cached responses.

## Several servers

The cache is in the memory of each server, and an event clears it only on the server where the change is made. The
others keep the old responses until they expire, so with several servers make `Expiration` short, see
[Deployment](../configuration/deployment.md).

## See also

- [Caching pages](../website/caching.md) of the website
- [Webhooks](../events/webhooks.md), to clear the cache of a frontend
