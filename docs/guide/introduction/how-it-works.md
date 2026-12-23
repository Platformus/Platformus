# How it works

A Platformus application is an ordinary ASP.NET Core application. It adds the modules of Platformus in `Program.cs`,
hosts the admin panel (a Blazor WebAssembly app), and serves the API, the files, and, optionally, the website:

```mermaid
flowchart LR
  editor["Editor"] --> admin["Admin panel<br/>(Blazor WebAssembly)"]
  admin -- "REST API" --> api
  frontend["Your frontend<br/>(Next.js, a mobile app)"] -- "REST API" --> api
  visitor["Visitor"] --> website["Website<br/>(ASP.NET Core MVC)"]
  subgraph app["Your ASP.NET Core application"]
    api["API"] --> services["Services"]
    website --> services
    files["File delivery"]
    services --> db[("Database<br/>(EF Core)")]
  end
  services --> storage[("File storage")]
  files --> storage
```

## The application

The server project references the packages of the modules it uses and adds them:

```csharp
builder.Services.AddDbContext<DbContext, AppDbContext>(options =>
  options.UseSqlite(connectionString));
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

builder.Services.AddPlatformusFiles();
```

The core module is always added. The database context is the application’s own: its `OnModelCreating` adds the tables of
the modules, so the database is created and migrated by Entity Framework Core as usual, with any provider.

The admin panel is a separate Blazor WebAssembly project (`MyWebsite.Admin`) with the admin modules of the same
features. The server project references it and serves it at `/admin` by `app.UsePlatformusAdmin()`. The admin panel
calls the API of its own host, like any other client (the API doesn’t know about it), so it can also be served
another way, e.g. as static files under the same host.

## The content

The content is described by the classes, created in the admin panel:

| Concept | What it is | Example |
|---|---|---|
| Class | A content type | “Blog post”, “Home page” |
| Member | A property of the objects of a class, of a member type | “Title” (single-line text), “Cover” (image) |
| Object | An item of the content, an instance of a class | The post “First flight” |
| Property | The value of a member in an object, in each culture if the member is localizable | “First flight” in English, “Перший політ” in Ukrainian |

![The Post class with its members](../../images/screenshots/admin-class.png)

A member type tells how the values are edited, stored, validated, filtered, and sorted: text, HTML, a number, a date,
a choice, a file or an image, a URL, or a relation to the objects of another class. The modules can add their own types
(e.g. a rating).

So a new content type needs no code and no database migration: its objects are stored in the same tables, and the API,
the admin panel, the filters, and the OpenAPI description are built from the class.

## The API

The objects of a class are served at `/api/v1/objects/{slug}` (e.g. `/api/v1/objects/posts`). The HTTP methods are
enabled for each class in the admin panel, for anyone or for an authorization policy, and the users of the admin panel
are allowed by their permissions anyway. The drafts are returned only to the ones who can manage the objects, or by the
token of their preview.

The other resources (the files, the users, the menus, the forms) and the entities of your own modules have the REST API
of [Magicalizer](https://magicalizer.net/): CRUD, filtering, sorting, paging, inclusion, and validation, from the
entity, model, and DTO classes.

The clients authenticate with the access tokens (by email and password, with the refresh tokens) or with the API keys.
The admin panel keeps its tokens in the HttpOnly cookies, so a script on a page can’t read them.

## The website

The website module is optional. It shows the published objects with the URLs as the pages of the site: the object of
the requested URL is rendered with the Razor view named by its class (e.g. `Views/Post.cshtml`), with the menus, the
forms, and the images available to the views. A headless application doesn’t add the module, and its frontend gets the
same objects through the API (e.g. `GET /api/v1/objects?url=/blog/first-flight`).

![A post of the blog, rendered by its view](../../images/screenshots/website-page.png)

## A request, step by step

What happens when a visitor opens `/blog/first-flight` on the built-in website:

1. The website finds the published object with this URL and its class (`Post`).
2. It picks the view of the class, `Views/Post.cshtml`, and creates its model (`PostViewModel`): the values of the
   members go to the properties with the same names, in the culture of the request, and the relations are loaded as
   objects.
3. The view renders the page, and the output cache keeps it until the content changes.

A frontend on another platform does the same with one API request, `GET /api/v1/objects?url=/blog/first-flight`, and
picks its template by the `classCode` of the response.

## The changes

The services of the content, the files, and the cultures publish the [events](../events/events.md) of the changes. The
events clear the cached API responses and the cached pages of the site, and they are posted to the
[webhooks](../events/webhooks.md) (e.g. so a Next.js site updates its pages). Since the events come from the services,
the changes made by your code (e.g. an import) are handled the same way as the ones made in the admin panel.

## Next

- [Modules and packages](modules-and-packages.md)
- [Requirements](requirements.md)
