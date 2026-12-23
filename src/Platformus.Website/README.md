# Platformus.Website

The website of a Platformus app (ASP.NET Core MVC): the pages of the objects with the URLs (each one is rendered with
the view of its class), the menus, the forms, the images, the sitemaps, and the RSS feeds. A headless app (e.g. with a
Next.js site or a mobile app) doesn't need it.

```csharp
builder.Services.AddPlatformus(p => p
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

WebApplication app = builder.Build();

app.UsePlatformusWebsite();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusWebsite();
app.Run();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
