# PlatformusApp

A website on [Platformus](https://platformus.net/), the open source CMS on ASP.NET Core: the website itself
(`PlatformusApp`) and its admin panel (`PlatformusApp.Admin`, a Blazor WebAssembly app hosted by the website).

## Running

```
cd PlatformusApp
dotnet run
```

On the first start the app creates the SQLite database (`PlatformusApp.db`), the administrator, and the content: the
“Page” class and the welcome page. The admin panel is at `/admin`, the email and the password of the administrator are
in `appsettings.json` (the password is generated with the app, change it in the admin panel).

## Content

A page is an object of the “Page” class with a URL, it's rendered with `Views/Page.cshtml` (the view of its class). The
welcome page is ordinary content: edit it or remove it in the admin panel. The other kinds of content (e.g. the
articles, with the list page and the categories) are the classes of their own, each one with its view (e.g. the
“Article” class and `Views/Article.cshtml`).

The samples (`samples` in the [repository](https://github.com/Platformus/Platformus)) show the rest: the menus, the
forms, the cultures, and the entities of the app's own (e.g. the products and the orders of the online store).

## Before publishing

- Set `AccessTokenGenerator:ServerKey` in an environment variable or a secret store, not in `appsettings.json` (it's
  generated with the app, but it must stay secret).
- Change the password of the administrator, and set `Account:Url` to the URL of the admin panel.
- Use another database if needed: replace `UseSqlite` in `Program.cs` (and the package in `PlatformusApp.csproj`), e.g.
  with `UseNpgsql` of `Npgsql.EntityFrameworkCore.PostgreSQL` or `UseSqlServer` of `Microsoft.EntityFrameworkCore.SqlServer`.

## Without the website

If only the API and the admin panel are needed (e.g. for a mobile app), remove the `Views` folder and the website lines
from `Program.cs` (`AddModule<WebsiteModule>`, `UsePlatformusWebsite`, and `MapPlatformusWebsite`).
