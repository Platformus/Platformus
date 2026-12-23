# Your first module

The content types are enough for the content, but not for everything: a booking of a table has its own rules, belongs to
the staff rather than to the editors, and is filtered by its dates every day. Such data is written in C#. This tutorial
adds the bookings of a restaurant to the website created by the [template](installation.md):

- an entity in your database, with its REST API;
- the permissions, so the roles decide who sees the bookings;
- the pages in the admin panel: a list with filters and a form;
- a widget on the home page of the admin panel.

![The bookings in the admin panel](../../images/screenshots/admin-bookings.png)

The complete code is in
[docs/samples/Bookings](https://github.com/Platformus/Platformus/tree/HEAD/docs/samples/Bookings).

> [!NOTE]
> Is it content or an entity? If the editors fill it in and a frontend shows it (a dish, a review, a page), it’s a
> [class](../content/classes.md) and needs no code. If it has its own logic, relations to your tables, or many records
> with their own queries, it’s an entity. See [Extending the server](../extending/overview.md).

## 1. Create the project

The server and the admin panel share the DTO, so it lives in a class library that both reference:

```console
cd MyWebsite
dotnet new classlib -o MyWebsite.Bookings
dotnet sln add MyWebsite.Bookings
dotnet add MyWebsite reference MyWebsite.Bookings
dotnet add MyWebsite.Admin reference MyWebsite.Bookings
```

Delete its `Class1.cs`. It needs only the abstractions of [Magicalizer](https://docs.magicalizer.net/), the library that
creates the API:

[!code-xml[](../../samples/Bookings/MyWebsite.Bookings/MyWebsite.Bookings.csproj)]

## 2. Describe a booking

Four small classes and a validator describe the data, one per layer. The entity is the table:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/Data/Entities/Booking.cs)]

The filter is what the lists can be filtered by:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/Filters/BookingFilter.cs)]

The model is what the services work with. It’s created from the entity and turns back to it:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/Domain/Models/Booking.cs)]

The DTO is what the clients send and get. `Magicalized` gives it the REST API, and `AuthorizedOnly` names the policies
of its methods:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/Api/Dto/Booking.cs)]

The validator checks the DTO, on the server and in the form of the admin panel:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/Api/Dto/Validators/BookingValidator.cs)]

And the codes of the permissions:

[!code-csharp[](../../samples/Bookings/MyWebsite.Bookings/BookingPermissions.cs)]

## 3. Add the table and the permissions

Both are in the database context of the server project. The permissions are ordinary rows, so they are in the seed data,
and the administrators get the second one:

[!code-csharp[](../../samples/Bookings/MyWebsite/AppDbContext.cs?highlight=22-39)]

The template creates the database once, by `EnsurePlatformusDatabaseCreatedAsync`, and doesn’t change an existing one.
In the development, delete `MyWebsite.db` to create it again (with the content), or switch to the
[migrations](../configuration/database.md) now.

## 4. Add the logic

Without a service of your own, the bookings are saved as they are. This one sets the time of the creation, and publishes
the [events](../events/events.md) of the changes, so they can be handled in the code or sent to a webhook. It’s found by
its base class, no registration is needed:

[!code-csharp[](../../samples/Bookings/MyWebsite/Services/BookingService.cs)]

## 5. Add the module

A module tells Platformus where the types are, and what to register. Its policies connect the methods of the API to the
permissions:

[!code-csharp[](../../samples/Bookings/MyWebsite/BookingsModule.cs)]

Add it in `Program.cs` of the server:

[!code-csharp[](../../samples/Bookings/MyWebsite/Program.cs#Modules)]

## 6. Try the API

Run the server and log in to get an access token:

```http
POST /api/v1/access-tokens
Content-Type: application/json

{ "identifier": "admin@example.com", "secret": "..." }
```

```json
{ "id": "eyJhbGciOi...", "refreshToken": "..." }
```

Create a booking with it:

```http
POST /api/v1/bookings
Authorization: Bearer eyJhbGciOi...
Content-Type: application/json

{ "name": "Neil", "phone": "+380501234567", "date": "2027-01-15T18:00:00Z", "guests": 4 }
```

```http
HTTP/1.1 201 Created
Location: /api/v1/bookings/1

{
  "id": 1,
  "name": "Neil",
  "phone": "+380501234567",
  "date": "2027-01-15T18:00:00Z",
  "guests": 4,
  "isConfirmed": false,
  "created": "2026-12-21T10:30:00Z"
}
```

The validator answers for an invalid one:

```http
HTTP/1.1 400 Bad Request

{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Date": ["The date must be in the future."],
    "Name": ["'Name' must not be empty."],
    "Guests": ["'Guests' must be between 1 and 12. You entered 20."]
  }
}
```

Filtering, sorting, and paging work too:

```http
GET /api/v1/bookings?isconfirmed.equals=false&date.from=2027-01-01&sort=date&limit=10
```

And without a token, any request is `401 Unauthorized`.

## 7. Add the list to the admin panel

The pages are Blazor components of the `MyWebsite.Admin` project. Add the namespaces to `_Imports.razor` first:

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/_Imports.razor)]

`Pages/BookingsPage.razor` is a list. `ListPageBase` keeps its sorting, page, and filters in the URL, and has the client
of the API; the page only loads the bookings and tells what the columns are:

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Pages/BookingsPage.razor)]

## 8. Add the form

`Pages/CreateOrEditBookingPage.razor` serves both addresses, `/bookings/create` and `/bookings/1/edit`:

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Pages/CreateOrEditBookingPage.razor)]

`PageForm` checks the booking by the validator from step 2, and shows its errors next to the fields, along with the ones
of the server.

![The form of a booking](../../images/screenshots/admin-booking-form.png)

## 9. Add the widget

`Widgets/BookingsWidget.razor` shows the bookings to confirm, and hides itself from the users without the permission:

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Widgets/BookingsWidget.razor)]

## 10. Add the admin module

The admin module adds the menu item and the widget, and registers the validator and the policies of the pages:

[!code-csharp[](../../samples/Bookings/MyWebsite.Admin/BookingsAdminModule.cs)]

Add it in `Program.cs` of the admin panel:

[!code-csharp[](../../samples/Bookings/MyWebsite.Admin/Program.cs#Modules)]

Run the application and open `/admin`:

![The widget with the new bookings on the home page](../../images/screenshots/admin-bookings-widget.png)

## What you’ve got

- The bookings are in your database and have a REST API with filtering, sorting, paging, and validation.
- The staff works with them in the admin panel, next to the content.
- A role can be allowed to view or manage only the bookings: the permissions are on its page in **Access → Roles**, with
  the ones of Platformus.
- Your code and other apps can react to the changes by the `Booking.Created`, `Booking.Edited`, and `Booking.Deleted`
  events.

## Next

- [Extending the server](../extending/overview.md) and [the admin panel](../admin/pages.md), with the details of each
  step
- [Webhooks](../events/webhooks.md), to tell another app about a new booking
- [Users see only their own data](../recipes/own-data.md), if the customers have to see their bookings
- [Testing](../recipes/testing.md)
