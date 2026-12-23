# Modules and packages

Platformus is split into modules, and each module into the packages of its layers, the same way as an application on
[Magicalizer](https://magicalizer.net/). An application references only the top packages of the modules it uses, the
rest come with them.

## The modules

| Module | What it adds | Required |
|---|---|---|
| Core | The users, the roles and the permissions, the API keys, the cultures, the configurations, the files, the events and the webhooks, and the admin panel itself | Always |
| Files | The delivery of the files, the image processing | For the files |
| Installation | The first administrator, created from the configuration | Usually |
| Content | The classes, the objects, the menus, the forms, and their API and admin pages | For the content |
| Website | The objects with the URLs as the pages of an ASP.NET Core MVC site | For the built-in website |

They are added in `Program.cs` of the server (`AddPlatformus(p => p.AddModule<ContentModule>())`) and of the admin panel
(`AddPlatformusAdmin(p => p.AddModule<ContentAdminModule>())`), the core module is always added.

## The packages an application references

The server project:

| Package | What it is for |
|---|---|
| `Platformus.Core.Api` | Adds Platformus to the application: `AddPlatformus` and `UsePlatformusCoreApi` |
| `Platformus.Core.Admin.Hosting` | Serves the admin panel at `/admin`: `UsePlatformusAdmin` |
| `Platformus.Files` | Delivers the files and processes the images: `AddPlatformusFiles` and `MapPlatformusFiles` |
| `Platformus.Installation.Api` | Creates the first administrator: `InstallationModule` and `InstallPlatformusAsync` |
| `Platformus.Content.Api` | The content: `ContentModule` |
| `Platformus.Website` | The website: `WebsiteModule`, `UsePlatformusWebsite`, and `MapPlatformusWebsite` |
| `Platformus.FileStorage.S3` | Keeps the files in Amazon S3 or a compatible service (optional) |
| `Platformus.FileStorage.AzureBlob` | Keeps the files in Azure Blob Storage (optional) |
| `Platformus.Core.Api.OpenApi`, `Platformus.Content.Api.OpenApi` | Describe the API in the OpenAPI document (optional) |

The admin panel project:

| Package | What it is for |
|---|---|
| `Platformus.Core.Admin` | The admin panel with the files, access, and configuration sections, and the components for your own pages |
| `Platformus.Installation.Admin` | The installation page: `InstallationAdminModule` |
| `Platformus.Content.Admin` | The content sections: `ContentAdminModule` |

The template (`dotnet new platformus`) references the ones a website needs:

![The solution created by the template, with its packages](../../images/screenshots/solution.png)

## The layers

Inside a module, the packages go by the layers, as in a Magicalizer application:

| Package | Layer | Contents |
|---|---|---|
| `*.Data.Entities` | Data | The entities of Entity Framework Core |
| `*.Data` | Data | The mapping of the entities to the tables |
| `*.Domain.Models` | Domain | The models the services work with |
| `*.Domain.Services` | Domain | The services: the business logic |
| `*.Api.Dto` | API | The DTOs: what the clients send and get |
| `*.Api` | API | The controllers, the authorization, and the module class |
| `*.Api.OpenApi` | API | The OpenAPI description |
| `*.Admin` | Admin panel | The pages and the components of the admin panel |
| `*.Shared` | All | The constants and the types shared by the server and the admin panel (e.g. the permissions) |

Your own modules can be split the same way, so their entities, models, and DTOs are referenced by the projects that need
them (e.g. the DTOs by the admin panel), or kept in one project.

## Next

- [Requirements](requirements.md)
- [Installation](../getting-started/installation.md)
