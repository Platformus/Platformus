# What is Platformus

Platformus is a headless CMS for .NET: a set of NuGet packages that adds an admin panel and a REST API for the content
to an ASP.NET Core application. The editors manage the content in the admin panel, and your website or app gets it
through the API (or the built-in website renders it with your Razor views).

The content types are created in the admin panel, without code. A class (e.g. “Blog post”) has members (a title, a
body, a cover image, a category), and each class gets its own API at once:

```http
GET    /api/v1/objects/posts?sort=-publicationdate&limit=10&include=category&culture=uk
GET    /api/v1/objects/posts/42
GET    /api/v1/objects?url=/blog/first-flight
POST   /api/v1/objects/posts
PUT    /api/v1/objects/posts
PATCH  /api/v1/objects/posts/42
DELETE /api/v1/objects/posts/42
```

![The posts of a blog in the admin panel](../../images/screenshots/admin-objects.png)

What the content can’t describe (e.g. the orders of an online store), you write in C#: your entities get their REST
API from [Magicalizer](https://magicalizer.net/), and their admin pages are made of the ready Blazor components.

## What you get

- **The content model** without code: the classes and their members of the built-in types (text, HTML, numbers, dates,
  choices, files and images, URLs, and the relations to the other objects), the singletons (e.g. the home page), the
  drafts, and the preview links.
- **The content API**: the objects of each class with sorting, paging, the related objects, the chosen fields, and the
  values in the chosen culture, and the object of a URL in one request. The HTTP methods are enabled for each class,
  for anyone or for an authorization policy.
- **The admin panel**: a Blazor WebAssembly app with the content, the files, the access, and the configuration
  sections, in the light and the dark themes, in English and Ukrainian.
- **The files**: the file manager with the folders, the images resized and cropped on the fly, the private files, and
  the storage on the disk, in Amazon S3, or in Azure Blob Storage.
- **The access**: the users, the roles with the permissions, the API keys, the account emails (e.g. a password reset).
- **The configurations**: the settings edited in the admin panel come to the app through `IConfiguration`.
- **The localization**: the cultures of the content, created in the admin panel.
- **The menus and the forms** of the site, with the form handlers (e.g. an email) and the captcha.
- **The caching and the webhooks**: the cached pages and responses are cleared by the changes themselves, and the same
  changes are posted to the webhooks.
- **The built-in website** (optional): the objects with the URLs as the pages of an ASP.NET Core MVC site, with the
  menus, the forms, the images, the sitemaps, and the RSS feeds.
- **OpenAPI**: each class has its own paths and schemas in the document.

The editors get a form for each class, with the fields of the member types and the values in each culture:

![The form of a post](../../images/screenshots/admin-object-form.png)

## What it doesn’t take from you

Platformus is a part of your ASP.NET Core application, not a separate product next to it:

- your `Program.cs` adds it like any other library, with the modules you need;
- your `DbContext`, your EF Core provider, and your migrations stay yours, and Platformus keeps its tables there;
- your own entities, services, and controllers live next to it, in the same application and the same database;
- the frontend is yours: any framework through the API, or your own Razor views with the built-in website.

## When it fits

Platformus fits the projects where a developer builds the backend and the editors manage the content: company and
product websites, blogs, online stores, mobile app backends, the content of SPAs and static sites. There, the admin
panel, the files, the access, and the API are the bulk of the work, and Platformus has them ready, while the parts that
are special to the project are written in C#.

It fits less when:

- the editors are to build the pages themselves from blocks and themes, without a developer (a page builder);
- the site is to be extended by installing the plugins and the themes from a marketplace;
- the team doesn’t work with .NET.

## Next

- [How it works](how-it-works.md)
- [Modules and packages](modules-and-packages.md)
