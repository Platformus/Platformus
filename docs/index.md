# Platformus documentation

Platformus is a headless CMS for .NET developers. It adds an admin panel and a REST API for the content to your ASP.NET
Core application: the content types are created in the admin panel without code, and everything special to your project
(the entities, the API, the admin pages) is written in C# next to it.

## Quick start

With the .NET 11 SDK installed, create and run a website with the admin panel, SQLite, and a welcome page.

```console
dotnet new install Platformus.Templates
dotnet new platformus -o MyWebsite
cd MyWebsite/MyWebsite
dotnet run
```

On the first run, the app creates the database, the administrator, and the welcome page. Append `/admin` to the URL
printed in the console, and log in with the email and the password from `appsettings.json` (the
`Installation:Administrator` section).

## Next steps

- **Building a website?** Follow [Your first website](guide/getting-started/your-first-website.md): a content type, its
  objects, and a Razor view.
- **Building a frontend or a mobile app?** Set up [a headless backend](guide/getting-started/headless-backend.md), then
  see the [HTTP API](guide/http-api/overview.md): the endpoints, filtering, authentication, and errors.
- **Need your own data in the admin panel?** Build [your first module](guide/getting-started/your-first-module.md): an
  entity with its REST API, admin pages, permissions, and a widget.
- **Adding Platformus to an existing app?** Follow the
  [installation guide](guide/getting-started/installation.md#into-an-existing-application).
- **Looking for a ready solution?** See the [recipes](guide/recipes/importing-content.md) and the
  [samples](guide/samples/personal-website.md).
- **Something doesn’t work?** Look the message up in [Common problems](guide/troubleshooting/common-problems.md).
- **Looking for a type or a method?** Browse the [API reference](api/Platformus.Core.Api.Extensions.yml).

## Links

- [platformus.net](https://platformus.net/), the website
- [GitHub](https://github.com/Platformus/Platformus), the source code and issues
- [NuGet](https://www.nuget.org/packages/Platformus.Templates), the template and the packages
- [Magicalizer](https://magicalizer.net/), the library the API of Platformus is built with
