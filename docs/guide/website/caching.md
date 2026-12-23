# Caching pages

The pages, the sitemap, and the feeds are cached by the output cache of ASP.NET Core, if the application uses it:

```csharp
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
```

A page is rendered once and served from the memory until the content changes. Any [event](../events/events.md) that
affects the content (an object, a menu, a form, a file, or your own entity) clears all the cached pages, so the visitors
don’t see the old content. `Website:CacheExpiration` (10 minutes by default) is a safety net for the changes made
bypassing the services, e.g. right in the database.

## What isn’t cached

The pages are cached by the URL with the query string and the culture. These requests always get a new page:

- with the `Authorization` header;
- after a form submission (the errors and the entered values are of one visitor);
- the previews of the drafts;
- the ones whose response sets a cookie, or isn’t `200 OK`.

> [!IMPORTANT]
> A cached page is the same for everyone. Keep the personal data (the name of the visitor, the number of the products in
> the cart) out of the pages, or load it by a separate request.

## Your own pages

The pages of your own controllers aren’t cached unless they have a policy. With the one of the website, they are cached
and cleared the same way as the pages of the objects:

```csharp
[OutputCache(PolicyName = WebsiteOutputCachePolicy.Name)]
public IActionResult Index() => this.View();
```

## Clearing by your code

Your services that publish the events clear the cache by themselves. If the data of a page comes from elsewhere (e.g. an
import that writes right to the tables), publish an event with `AffectsContent` when it’s done, see
[Events](../events/events.md#your-own-events).

## Several servers

The cache is in the memory of each server, and an event clears it only where the change is made. The other servers show
the new content when their pages expire, so make `Website:CacheExpiration` shorter, or keep the output cache in Redis,
see [Deployment](../configuration/deployment.md#several-servers).

## See also

- [Caching responses](../http-api/caching.md) of the API
- [Events](../events/events.md)
- [Output caching in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/output)
