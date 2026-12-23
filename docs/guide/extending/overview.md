# Extending the server

Platformus is a library in your ASP.NET Core application, so it’s extended by ordinary C#: your own tables next to its
ones, your own services, controllers, and pages. What repeats in each project (the API, the permissions, the admin
pages) has ready building blocks.

## A class or an entity?

This is the first decision about any new data:

| | A class | An entity |
|---|---|---|
| Created | In the admin panel, without code | In C#, with a migration |
| Changed | At any time, by the users with the permission | With a deployment |
| Storage | The values are rows of the common tables | Its own table with typed columns and indexes |
| Logic | The checks of the member types | Any |
| API and admin pages | Ready | The API is created by Magicalizer, the pages are made of the ready components |
| Fits | Pages, posts, dishes, reviews, the settings of a site | Orders, bookings, stock, the integrations, millions of rows |

They work together: an order of the visitors is an entity, and the pages around it are objects. If a class outgrows its
content role, an entity replaces it later.

## What can be added

| What | Where | Page |
|---|---|---|
| Your own data with the API | The server | [Entities](entities.md) |
| Logic of the data, transactions | The server | [Services](services.md) |
| Handlers of the forms (e.g. to a CRM) | The server | [Form handlers](form-handlers.md) |
| Reactions to the changes (e.g. a search index) | The server | [Events](../events/events.md) |
| Member types (e.g. a rating) | Both | [Your own member types](member-types.md) |
| Permissions | Both | [Permissions](../access/permissions.md#your-own-permissions) |
| Pages, menu items, and widgets of the admin panel | The admin panel | [Extending the admin panel](../admin/pages.md) |
| Pages of the site | The server | [Pages and views](../website/pages-and-views.md), or usual MVC |

The easiest way to see it together is [Your first module](../getting-started/your-first-module.md): one entity through
all the layers.

## The layers

A small module can be one class library with the DTOs shared by the server and the admin panel, as in the tutorial. A
large one is split the same way as Platformus itself. E.g. the shop of the [Ecommerce](../samples/ecommerce.md) sample:

| Project | What it has |
|---|---|
| `Ecommerce.Data.Entities` | The entities and their filters |
| `Ecommerce.Domain.Models` | The models |
| `Ecommerce.Api.Dto` | The DTOs and their validators |
| `Ecommerce.Shared` | The member types and the constants, used by the server and the admin panel |
| `Ecommerce` | The server: the module, the database context, the services, the controllers of the site |
| `Ecommerce.Admin` | The admin panel: the module, the pages, the widgets |

## See also

- [Modules and packages](../introduction/modules-and-packages.md) of Platformus
- [Your first module](../getting-started/your-first-module.md)
