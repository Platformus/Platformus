# Pages and views

The website module shows the content as the pages of an ASP.NET Core MVC site: each published object with a URL is a
page, rendered with the Razor view of its class. The editors create the pages in the admin panel, and you write only
the views.

![A page of the Personal Blog sample](../../images/screenshots/website-page.png)

## How a page is found

The website is the fallback of the routing: a request that no other endpoint handles (e.g. the API or a controller of
your own) and that isn’t a file is the URL of an object.

1. The object with this URL is found among the published ones (or a draft with the token of its preview).
2. Its class picks the view: `Views/{ClassCode}.cshtml` (e.g. `Views/Post.cshtml`).
3. The view gets the object as its model and renders the page.

A URL without an object is 404, and an object without a view is an error with the path of the view to add. The pages of
your own controllers and Razor pages work as usual, next to the website.

```csharp
builder.Services.AddPlatformus(p => p
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

// ...

app.UsePlatformusWebsite();
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusWebsite();
```

`UsePlatformusWebsite` redirects the URLs to their only form (`/about/` and `/EN/about` become `/about` and
`/en/about`), so a page has no duplicates for the search engines. `MapPlatformusWebsite` maps the pages, the form
submissions, the sitemap, and the RSS feeds.

> [!IMPORTANT]
> The order of the middleware matters: `UsePlatformusWebsite` handles the culture of the URL before the localization and
> the routing, and the output cache goes after both.

## The model

The model of a view is the object as the type of its `@model`: the properties match the member codes ignoring case.

```csharp
public class PostViewModel
{
  public int Id { get; set; }
  public string? Title { get; set; }
  public string? Preview { get; set; }
  public string? Content { get; set; }
  public DateTime? PublicationDate { get; set; }
  public CategoryViewModel? Category { get; set; }
  public IEnumerable<TagViewModel>? Tags { get; set; }
}
```

```cshtml
@model PostViewModel
@{
  ViewBag.Title = Model.Title;
  ViewBag.MetaDescription = Model.Preview;
}

<article class="container py-5">
  <h1>@Model.Title</h1>
  <p>@Model.PublicationDate?.ToString("D")</p>
  <div>@Html.Raw(Model.Content)</div>
  @foreach (TagViewModel tag in Model.Tags ?? [])
  {
    <span class="badge text-bg-secondary">@tag.Name</span>
  }
</article>
```

- The relations are loaded as the objects of the property types (e.g. `Category` and `Tags`), with their own relations.
- An image or a file is an object with `Id`, `Name`, `Url`, `ContentType`, `Size`, and `Alt`, or its URL if the
  property is a `string`.
- `Id`, `IsPublished`, `Created`, and `Modified` get the fields of the object.
- The properties that match no member are left as they are, so a model can have its own ones.

A view without a model type gets the values by the member codes, handy for the simple pages:

```cshtml
<h1>@Model["Title"]</h1>
@Html.Raw(Model["Content"])
```

## The layout

The views use the layout of the application as usual (`Views/Shared/_Layout.cshtml` and `_ViewStart.cshtml`). The tag
helpers and the view components of Platformus are added in `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, Platformus.Website
```

## Options

The `Website` section of the configuration (or `services.Configure<WebsiteOptions>`):

| Option | Default | What it does |
|---|---|---|
| `TemplatePath` | `~/Views/{0}.cshtml` | The path of the view of a class, `{0}` is the class code |
| `Templates` | | The views of some classes, e.g. `"Post": "~/Views/Blog/Article.cshtml"` |
| `ExcludedClasses` | | The classes whose objects aren’t pages, even with the URLs (e.g. the ones for a mobile app only) |
| `UseCultureSegment` | `false` | The URLs start with the culture, see [Multilingual sites](multilingual-sites.md) |
| `TimeZone` | `UTC` | The time zone of the site (e.g. `Europe/Kyiv`), see below |
| `ImageWidths` | 480, 960, 1440, 1920 | The widths of the resized images, see [Images](images.md) |
| `RssFeeds` | | The RSS feeds, see [Sitemap and RSS](sitemap-and-rss.md) |
| `CacheExpiration` | 10 minutes | The longest time a page is cached |
| `FormSubmissionsPath` | `/form-submissions` | The path the forms are submitted to |

The moments (e.g. `Created` or a date and time member) are in UTC, so a view shows them in the time zone of the site:

```cshtml
@using Microsoft.Extensions.Options
@inject IOptions<WebsiteOptions> WebsiteOptions

<time>@WebsiteOptions.Value.ToSiteTime(Model.Created).ToString("g")</time>
```

## See also

- [Lists](lists.md)
- [Images](images.md)
- [Your first website](../getting-started/your-first-website.md)
