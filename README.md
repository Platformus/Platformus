# Platformus

<img src="platformus_logo.svg" alt="Platformus logo" width="96">

Platformus is a simple headless CMS for .NET developers: a ready admin panel and a REST API for the content of your
websites and apps. It’s a set of NuGet packages that becomes a part of your ASP.NET Core application, not a separate
product next to it.

The content types are created in the admin panel without code, and each one gets its own API at once. What the content
can’t describe (e.g. the orders of an online store), you write in C#: your entities get the REST API and the admin
pages of the same look.

![The posts of a blog in the admin panel](docs/images/screenshots/admin-objects.png)

[Website](https://platformus.net/) · [Documentation](https://docs.platformus.net/) · [Samples](#samples)

## Quick start

With the .NET 11 SDK installed, create and run a website with the admin panel, SQLite, and a welcome page.

```
dotnet new install Platformus.Templates
dotnet new platformus -o MyWebsite
cd MyWebsite/MyWebsite
dotnet run
```

On the first run, the app creates the database, the administrator, and the welcome page. Append `/admin` to the URL
printed in the console, and log in with the email and the password from `appsettings.json` (the
`Installation:Administrator` section, the password is generated for each new website).

What to do next:

* [Your first website](https://docs.platformus.net/guide/getting-started/your-first-website.html): a content type, its
  objects, and a Razor view.
* [A headless backend](https://docs.platformus.net/guide/getting-started/headless-backend.html): the same without the
  built-in website, for Next.js, React, Vue, or a mobile app.
* [Your first module](https://docs.platformus.net/guide/getting-started/your-first-module.html): your own entity with
  its API, admin pages, permissions, and a widget.
* [Installation into an existing application](https://docs.platformus.net/guide/getting-started/installation.html#into-an-existing-application).

## Features

* **Content model** without code: the classes and their members (texts, HTML, numbers, dates, choices, files, images,
  URLs, relations), the drafts, and the preview links.
* **Content API** of each class: filtering, sorting, paging, the related objects, the chosen fields and culture, and the
  OpenAPI description. Each HTTP method is opened to anyone or by a permission.
* **Admin panel** on Blazor WebAssembly and Bootstrap: the light and the dark themes, English and Ukrainian, and the
  ready components for the pages and the widgets of your own.
* **Your own entities** with the REST API built by [Magicalizer](https://magicalizer.net/), in your `DbContext` and with
  your migrations.
* **Files**: the file manager, the images resized and cropped on the fly, the private files, and the storage on the
  disk, in Amazon S3 (or a compatible service), or in Azure Blob Storage.
* **Access**: the users, the roles and the permissions, the API keys.
* **Localization** of the content in any number of cultures.
* **Menus and forms**, with the form handlers (e.g. an email) and the captcha.
* **Caching, events, and webhooks**: a change of the content clears the cache and is sent to your code and other apps.
* **Built-in website** (optional): the objects as the pages of an ASP.NET Core MVC site, with the sitemap and the RSS.

Any relational provider of EF Core works: the template uses SQLite, and PostgreSQL or SQL Server is set by replacing
`UseSqlite` and its package.

## How it looks in the code

`Program.cs` adds Platformus with the modules you need:

```csharp
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);
```

A frontend gets the content by HTTP, a list of the objects or the object of a URL:

```http
GET /api/v1/objects/posts?sort=-publicationdate&limit=10&include=category&culture=en
GET /api/v1/objects?url=/blog/first-flight&culture=en
```

And a form of your own entity in the admin panel is made of the ready components, without CSS and JavaScript:

```razor
<PageForm Model="Product" OnValidSubmit="OnValidSubmit">
  <TextField id="name" DisplayName="Name" @bind-Value="Product.Name" />
  <NumberField TValue="decimal" id="price" DisplayName="Price" @bind-Value="Product.Price" />
  <ImageField id="photo" DisplayName="Photo" Folder="products" @bind-Value="Product.PhotoId" @bind-File="Product.Photo" />
  <Buttons>
    <SaveButton />
    <CancelButton Url="/products" />
  </Buttons>
</PageForm>
```

![The products of an online store in the admin panel](docs/images/screenshots/admin-ecommerce-products.png)

## Samples

| Sample | What it shows | Demo |
|---|---|---|
| [Personal Website](https://github.com/Platformus/Platformus-Sample-Personal-Website) | The simplest one: everything is content, and the code is only the views | [Demo](https://personal-website-demo.platformus.net/) |
| [Personal Blog](https://github.com/Platformus/Platformus-Sample-Personal-Blog) | A blog with the categories, the tags, the comments, and the RSS | [Demo](https://personal-blog-demo.platformus.net/) |
| [Headless Blog](https://github.com/Platformus/Platformus-Sample-Headless-Blog) | The same blog with the site on Next.js, updated by the webhooks | |
| [Ecommerce](https://github.com/Platformus/Platformus-Sample-Ecommerce) | An online store: its own module with the products, the cart, and the orders | [Demo](https://ecommerce-demo.platformus.net/) |
| [Fitness App Backend](https://github.com/Platformus/Platformus-Sample-Fitness-App-Backend) | The API and the admin panel of a mobile app, without a site | [Demo](https://fitness-app-backend-demo.platformus.net/) |

Each sample is a separate repository, and creates its database with the content on the first run.

The admin panels of the demos are at `/admin`: log in as `admin@platformus.net` with the password `Platformus123!`. The
content of the demos is reset regularly, so feel free to change it.

## Packages

An application references only the top packages of the modules it uses, the rest come with them:

| Package | Contents |
|---|---|
| `Platformus.Templates` | The template of a new application (`dotnet new platformus`) |
| `Platformus.Core.Api`, `Platformus.Core.Admin`, `Platformus.Core.Admin.Hosting` | The core and the admin panel |
| `Platformus.Content.Api`, `Platformus.Content.Admin` | The content |
| `Platformus.Files` | The delivery of the files and the images |
| `Platformus.Installation.Api`, `Platformus.Installation.Admin` | The first administrator |
| `Platformus.Website` | The built-in website |
| `Platformus.FileStorage.S3`, `Platformus.FileStorage.AzureBlob` | The file storages |
| `Platformus.Core.Api.OpenApi`, `Platformus.Content.Api.OpenApi` | The OpenAPI description |

See [Modules and packages](https://docs.platformus.net/guide/introduction/modules-and-packages.html) for the details.

## Contributing

Bug reports, questions, ideas, and pull requests are welcome in the
[issues](https://github.com/Platformus/Platformus/issues). To build and test Platformus:

```
dotnet build Platformus.slnx
dotnet test Platformus.slnx
```

See [Contributing](https://docs.platformus.net/guide/about/contributing.html) for the details.

## Links

Author: https://sikorsky.pro/

## License

Licensed under the [Apache License 2.0](LICENSE.txt), see also [NOTICE.txt](NOTICE.txt).
