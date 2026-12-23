# Sitemap and RSS

The website makes the sitemap and the RSS feeds from the published objects, so they need no pages of their own.

## Sitemap

`/sitemap.xml` lists the published pages, with their last change times, in each culture if the URLs start with them.
The pages of the excluded classes aren’t there. Add it to `robots.txt`:

```
Sitemap: https://www.example.com/sitemap.xml
```

The pages of your own controllers (e.g. a search page) are added by a provider:

```csharp
public class AppSitemapNodeProvider : ISitemapNodeProvider
{
  public Task<IEnumerable<SitemapNode>> GetNodesAsync(CancellationToken cancellationToken = default) =>
    Task.FromResult<IEnumerable<SitemapNode>>([new SitemapNode("/search"), new SitemapNode("/cart")]);
}
```

```csharp
builder.Services.AddScoped<ISitemapNodeProvider, AppSitemapNodeProvider>();
```

A URL is a path of the site (the culture is added for each one) or an absolute URL.

## RSS

A feed lists the newest published objects of a class (e.g. the posts of a blog):

```csharp
builder.Services.Configure<WebsiteOptions>(options =>
  options.RssFeeds.Add(new RssFeed {
    Path = "/blog/rss.xml",
    Title = "Space travel blog",
    ClassCode = "Post",
    DescriptionMemberCode = "Preview"
  })
);
```

The titles of the items are the values of the title member of the class, the links are their URLs, and the descriptions
are the values of `DescriptionMemberCode`. `MaxItems` is the number of the items (20 by default). Link the feed in the
layout, so the readers find it:

```cshtml
<link href="/blog/rss.xml" rel="alternate" type="application/rss+xml" title="Space travel blog" />
```

The items of other sources (or of a feed without a class) are added by an `IRssItemProvider`, as the sitemap nodes.

## See also

- [Pages and views](pages-and-views.md)
- [Multilingual sites](multilingual-sites.md)
