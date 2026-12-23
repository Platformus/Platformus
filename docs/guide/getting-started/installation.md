# Installation

The quickest start is the template: a website with the admin panel, the SQLite database, and a welcome page. Platformus
can also be added to an existing ASP.NET Core application (see below).

## From the template

Install the template and create the website:

```console
dotnet new install Platformus.Templates
dotnet new platformus -o MyWebsite
```

The template creates a solution of two projects:

| Project | What it is |
|---|---|
| `MyWebsite` | The ASP.NET Core application: the API, the files, the website, and the hosting of the admin panel |
| `MyWebsite.Admin` | The admin panel, a Blazor WebAssembly app |

Run the website:

```console
cd MyWebsite/MyWebsite
dotnet run
```

On the first start, it creates the SQLite database (`MyWebsite.db`), the administrator, a content type (the “Page”
class), and the welcome page, and opens the site in the browser:

![The welcome page of the new website](../../images/screenshots/template-welcome.png)

## Logging in

The admin panel is at `/admin`. The email and the password of the administrator are in `appsettings.json`, the password
is generated with the website:

```json
"Installation": {
  "Administrator": {
    "Email": "admin@example.com",
    "Password": "ADMIN-PASSWORD-..."
  }
}
```

![The login page of the admin panel](../../images/screenshots/admin-login.png)

After logging in, the admin panel opens its home page, with the menu of the sections. The page is for the widgets of
your own (e.g. the latest orders), so it’s empty in a new website:

![The home page of the admin panel](../../images/screenshots/admin-home.png)

> [!TIP]
> Change the password of the administrator after logging in (**Profile → Change password**), and remove the
> `Installation` section from `appsettings.json`. The installer creates the administrator only if there are no users, so
> the section isn’t used anymore.

## What the template has

`Program.cs` of the website adds the modules, creates the database, the administrator, and the content, and serves the
admin panel, the API, the files, and the pages:

```csharp
builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

builder.Services.AddPlatformusFiles();
builder.Services.AddScoped<ContentSeeder>();

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();
await app.InstallPlatformusAsync();

using (IServiceScope scope = app.Services.CreateScope())
  await scope.ServiceProvider.GetRequiredService<ContentSeeder>().SeedAsync();

// ...

app.UsePlatformusAdmin();
app.UseStaticFiles();
app.UsePlatformusWebsite();
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();
```

- `AddPlatformusDatabase` adds the configurations edited in the admin panel to the configuration of the application.
- `InstallPlatformusAsync` creates the administrator from the configuration, and `ContentSeeder` creates the “Page”
  class and the welcome page. Both skip what exists already, and both can be removed after the first start.
- The welcome page is ordinary content: an object of the “Page” class with the URL `/`, rendered with
  `Views/Page.cshtml`. Edit it or remove it in the admin panel.

`Program.cs` of the admin panel adds the admin modules of the same features:

```csharp
builder.Services.AddPlatformusAdmin(p => p
  .AddModule<InstallationAdminModule>()
  .AddModule<ContentAdminModule>()
);
```

## Into an existing application

Platformus is added to an existing ASP.NET Core application the same way as in the template:

1. Reference the packages of the server (`Platformus.Core.Api`, `Platformus.Core.Admin.Hosting`, `Platformus.Files`,
   `Platformus.Installation.Api`, `Platformus.Content.Api`, and `Platformus.Website` for the built-in website), see
   [Modules and packages](../introduction/modules-and-packages.md).
2. Add the tables of the modules to your database context:

   ```csharp
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
     PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
     PlatformusContentDbContext.OnModelCreating(this, modelBuilder);
     base.OnModelCreating(modelBuilder);
   }
   ```

   Register the context as `DbContext` too (`AddDbContext<DbContext, AppDbContext>`), as Platformus works with it, and
   create the tables by a migration or by `EnsurePlatformusDatabaseCreatedAsync`.
3. Add the modules and the middleware to `Program.cs`, as above.
4. Create a Blazor WebAssembly project for the admin panel with the admin packages (`Platformus.Core.Admin`,
   `Platformus.Installation.Admin`, and `Platformus.Content.Admin`), and reference it from the server project.
5. Add the settings to `appsettings.json`: the administrator (`Installation:Administrator`), the key of the access
   tokens (`AccessTokenGenerator:ServerKey`), the file storage (`FileStorage`), and the URL of the admin panel
   (`Account:Url`). The template has them all, so it’s the easiest to copy them from a new website.

## Before publishing

- Set `AccessTokenGenerator:ServerKey` in an environment variable or a secret store, not in `appsettings.json`: it’s
  generated with the website, but it must stay secret.
- Set `Account:Url` to the URL of the admin panel (the links of the
  account emails lead to it), and `FileStorage:BaseUrl` to the public URL of the files.
- Use another database if needed: replace `UseSqlite` (and its package) with the provider of your database.

The whole list is in [Deployment](../configuration/deployment.md).

## Next

- [The admin panel](admin-panel.md), a tour of its sections
- [Your first website](your-first-website.md)
- [A headless backend](headless-backend.md)
- [Common problems](../troubleshooting/common-problems.md), if something doesn’t start
