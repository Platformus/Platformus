# Modules

A module adds a part of an application to Platformus: tells where its types are, and registers its services. The server
and the admin panel have their own modules, as they are separate applications.

## A server module

[!code-csharp[](../../samples/Bookings/MyWebsite/BookingsModule.cs)]

| Member | What it’s for |
|---|---|
| `Assemblies` | The assemblies with the entities, the models, the DTOs, the services, and the validators |
| `ConfigureServices` | The services and the policies of the module |
| `MemberTypes` | The [member types](member-types.md) of the module. Derive it from `PlatformusContentModule` for that |

It’s added in `Program.cs`:

[!code-csharp[](../../samples/Bookings/MyWebsite/Program.cs#Modules)]

The core module is always added. The order isn’t important, and a module added twice is added once.

> [!NOTE]
> A module is needed for the types in other assemblies: they have to be loaded before Magicalizer looks for the entities
> and the DTOs. If everything is in the project of the application itself, it works without a module, and the services
> are registered right in `Program.cs`.

## An admin module

[!code-csharp[](../../samples/Bookings/MyWebsite.Admin/BookingsAdminModule.cs)]

| Member | What it’s for |
|---|---|
| `Assemblies` | The assemblies with the pages. The one of the module is there by default |
| `ConfigureServices` | The services, the validators of the forms, and the policies of the pages |
| `GetNavAsync` | The [menu items](../admin/menu-widgets-and-brand.md) |
| `HomePageWidgets` | The [widgets](../admin/menu-widgets-and-brand.md#home-page-widgets) of the home page |
| `MemberTypes` | The member types. Derive it from `PlatformusContentAdminModule` for that |

It’s added in `Program.cs` of the admin panel:

[!code-csharp[](../../samples/Bookings/MyWebsite.Admin/Program.cs#Modules)]

## The database context

The modules of Platformus add their tables to your context, and the tables of your own modules are added next to them:

[!code-csharp[](../../samples/Bookings/MyWebsite/AppDbContext.cs?highlight=19-28)]

So your entities can refer to the ones of Platformus (e.g. an order to its user, a product to a file), and the changes
of both are saved in one transaction.

## See also

- [Entities](entities.md)
- [Admin pages](../admin/pages.md)
- [Database](../configuration/database.md), the migrations
