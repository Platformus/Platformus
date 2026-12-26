# Permissions

A permission allows to view or to manage a part of the admin panel and the API. Each part has two of them: the view
one and the manage one, which includes viewing.

## Built-in permissions

| Permission | What it allows |
|---|---|
| `Content.View`, `Content.Manage` | The objects of all the classes, the menus, and the forms |
| `Content.{Class}.View`, `Content.{Class}.Manage` | The objects of one class (e.g. `Content.Post.Manage`), see [Classes](../content/classes.md#permissions) |
| `DataModel.View`, `DataModel.Manage` | The classes, their members, and their API methods |
| `Files.View`, `Files.Manage` | The file manager, and the URLs of the private files (see [Private files](../files/private-files.md)) |
| `Access.View`, `Access.Manage` | The users, their credentials, and the roles |
| `Configuration.View`, `Configuration.Manage` | The cultures and the [configurations](../configuration/configurations.md#the-protected-sections) (only for the ones you trust as the administrators) |

The admin panel shows only the sections the user can view, and the API checks the same permissions, so the admin panel
isn’t the only protection.

## Typical roles

| Role | Permissions |
|---|---|
| Editors | `Content.Manage`, `Files.Manage` |
| Authors of a blog | `Content.Post.Manage`, `Content.Category.View`, `Files.Manage` |
| Developers | `DataModel.Manage`, `Configuration.Manage`, `Content.View` |
| A website build (an API key) | `Content.View` |

## Your own API

The API of your own [entities](../extending/entities.md) is protected by the same permissions, by the policies of its
DTOs:

```csharp
builder.Services.AddAuthorization(options =>
{
  // The products are managed by the editors of the content.
  options.AddCrudPolicies<Api.Dto.Product>(Permissions.ContentView, Permissions.ContentManage);
  options.AddCrudPolicies<Api.Dto.Order>(Permissions.ContentView, Permissions.ContentManage);
});
```

`AddCrudPolicies` lets the view permission read (GET) and the manage one change (POST, PUT, PATCH, DELETE);
`AddRPolicies` makes a read-only API. The names of the policies are taken from the `[AuthorizedOnly]` attributes of the
DTOs.

Your own controllers and minimal APIs check the permissions by a policy too:

```csharp
builder.Services.AddAuthorization(options =>
  options.AddPermissionPolicy("Reports", Permissions.ContentView, "Reports.View")
);

app.MapGet("/api/v1/reports/sales", GetSalesReport).RequireAuthorization("Reports");
```

A policy of `AddPermissionPolicy` is satisfied by any of its permissions, and it authenticates by the Platformus
tokens and API keys. The Platformus scheme isn’t the default one, so the application can have its own authentication
(e.g. the cookies of the customers of a shop) next to it.

## Your own permissions

A module can have its own permissions, so a role manages the bookings but not the content. A permission is a row of the
database with a code, created by the seed data, and it appears on the pages of the roles:

[!code-csharp[](../../samples/Bookings/MyWebsite/AppDbContext.cs#Permissions)]

The server connects the policies of the DTO to them:

```csharp
options.AddCrudPolicies<Booking>(BookingPermissions.View, BookingPermissions.Manage);
```

And the admin panel registers them, so its pages, menu items, and buttons can use the codes as the policies:

```csharp
services.AddAuthorizationCore(options =>
  options.AddPermissionPolicies(BookingPermissions.View, BookingPermissions.Manage)
);
```

```razor
@attribute [Authorize(Policy = BookingPermissions.View)]
```

The whole module is in [Your first module](../getting-started/your-first-module.md).

## Opening the API to others

A policy of Platformus is extended with another one, so a part of the API is opened (e.g. to the visitors) without
changing the existing permissions:

```csharp
builder.Services.AddAuthorization(options =>
{
  // Anyone can read the products and the menus.
  options.ExtendPolicy<Api.Dto.Product>(HttpMethod.Get, p => p.RequireAssertion(_ => true));
  options.ExtendPolicies(
    [PlatformusPolicies.Of<Menu>(HttpMethod.Get), PlatformusPolicies.Of<MenuItem>(HttpMethod.Get)],
    p => p.RequireAssertion(_ => true)
  );
});
```

The types are the DTOs of `Platformus.Content.Api.Dto`, and `HttpMethod` is the one of
`Magicalizer.Api.Dto.Abstractions`. The request is allowed if the existing policy or the new one is satisfied. The
objects of the classes are opened in the admin panel instead (see [Classes](../content/classes.md#the-api)).

## See also

- [Classes](../content/classes.md#permissions), the permissions of a class
- [Users see only their own data](../recipes/own-data.md)
- [Your first module](../getting-started/your-first-module.md)
