# Multilingual sites

A multilingual site has the same pages in several cultures: the localizable values of the objects, the menus, and the
forms are in each one (see [Localization](../content/localization.md)), and the views pick the culture of the request.

## The culture in the URL

With `UseCultureSegment`, the URLs of the pages start with the culture, so each page has its own URL in each culture
for the visitors and the search engines:

```json
"Website": {
  "UseCultureSegment": true
}
```

| Request | Page |
|---|---|
| `/en/about` | The object with the URL `/about` in English |
| `/uk/about` | The same object in Ukrainian |
| `/` | A redirect to the culture of the browser, or to the default one |

The menus, the RSS feeds, the sitemap, and the forms add the culture to their URLs. In the views, add it to your own
links too, e.g. with a small helper:

```cshtml
@{
  string LocalUrl(string url) => $"/{CultureInfo.CurrentUICulture.TwoLetterISOLanguageName}{(url == "/" ? "" : url)}";
}

<a href="@LocalUrl("/blog")">Blog</a>
```

Without `UseCultureSegment`, a page has one URL, and the culture is chosen by the request localization (e.g. by the
language of the browser or a cookie).

## The switch of the languages

The same page in another culture is the same URL with another first segment:

```cshtml
@{
  string path = Context.Request.Path.Value!;
  string rest = path.Length > 3 ? path[3..] : "";
}

<a href="/en@(rest)" hreflang="en">English</a>
<a href="/uk@(rest)" hreflang="uk">Українська</a>
```

Add the alternates to the head of the layout too, so the search engines know the pages in the other cultures:

```cshtml
<link rel="alternate" hreflang="en" href="https://www.example.com/en@(rest)" />
<link rel="alternate" hreflang="uk" href="https://www.example.com/uk@(rest)" />
```

![The switch of the languages on the site](../../images/screenshots/website-cultures.png)

## Your own pages

The routes of your own controllers get the culture by the `culture` constraint, which matches only the cultures of the
site:

```csharp
[HttpGet(CultureRouteConstraint.RouteSegment + "/cart")]
public IActionResult Cart() => View();
```

It matches `/en/cart` and `/uk/cart`, but not `/de/cart` if there is no German.

## The texts of the views

The texts of the layout and the views that aren’t content (e.g. “Read more”) are translated the ASP.NET Core way, with
the resources and `IViewLocalizer`, or, for a few of them, by the culture in the view:

```cshtml
@(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "uk" ? "Читати далі" : "Read more")
```

## See also

- [Localization](../content/localization.md)
- [Sitemap and RSS](sitemap-and-rss.md)
- [Pages and views](pages-and-views.md)
