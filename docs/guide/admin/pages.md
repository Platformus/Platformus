# Admin pages

A page of your own in the admin panel is a Blazor component of the admin project. The ready base classes and components
give it the look and the behavior of the other pages: the loading, the permissions, the messages, the confirmations.

This section has the reference of each part. The whole path, from an entity to a widget, is in
[Your first module](../getting-started/your-first-module.md).

![A page of an own entity](../../images/screenshots/admin-bookings.png)

## A page

```razor
@page "/bookings/{id:int}"
@inherits PageBase
@attribute [Authorize(Policy = BookingPermissions.View)]
@inject IApiClient1K<int, Booking, BookingFilter> BookingApiClient

<PageTitle>Booking</PageTitle>

<Breadcrumb Items="BreadcrumbItems" />
<Heading Text="Booking">
  <ContextActions>
    <EditActionButton Url="@($"/bookings/{Id}/edit")" />
    <DeleteActionButton OnClick="@(() => DeleteAsync(BookingApiClient, Id, "/bookings"))" />
  </ContextActions>
</Heading>
<LoadingContent IsLoaded="IsLoaded">
  <p>@Booking?.Name, @Booking?.Guests guests</p>
</LoadingContent>
<ConfirmDialog @ref="Dialog" />

@code {
  [Parameter] public int Id { get; set; }

  private Booking? Booking { get; set; }
  private List<BreadcrumbItem> BreadcrumbItems { get; set; } = [new BreadcrumbItem { Url = "/bookings", Text = "Bookings" }];

  protected override async Task LoadAsync(CancellationToken cancellationToken)
  {
    this.Booking = await this.BookingApiClient.GetByIdAsync(this.Id, cancellationToken: cancellationToken);

    if (this.Booking == null)
      this.NavigationManager.NotFound();
  }
}
```

The addresses are without `/admin`: the components add it. In the code, navigate by
`NavigationManager.NavigateToAdmin("/bookings")`.

## PageBase

| Member | What it does |
|---|---|
| `LoadAsync` | Override it to load the data. It runs when the page is opened, and again when its address changes |
| `IsLoaded` | Whether the data is loaded, for `LoadingContent` |
| `ReloadAsync` | Loads the data again |
| `DeleteAsync` | Asks for the confirmation, deletes the item by the API client, then reloads the page or goes to the given address. It needs `<ConfirmDialog @ref="Dialog" />` on the page |
| `RunBulkActionAsync` | Runs an action for the selected items, with a confirmation |
| `IsAuthorizedAsync` | Whether the user satisfies a policy |
| `GetUserAsync` | The current user |
| `ToastService` | The messages in the corner of the screen |

A list is derived from `ListPageBase`, see [Admin lists](lists.md).

## The API client

`IApiClient1K<TKey, TDto, TFilter>` is registered for each DTO with an endpoint, yours and the ones of Platformus:

```razor
@inject IApiClient1K<int, Booking, BookingFilter> BookingApiClient
@inject IApiClient1K<int, User, UserFilter> UserApiClient
```

| Method | What it does |
|---|---|
| `GetAllAsync(filter, sort, offset, limit, inclusions)` | Gets a list, with the total count |
| `GetByIdAsync(id, inclusions)` | Gets an item, or `null` |
| `PostAsync(dto)`, `PutAsync(dto)` | Save an item. `ApiResult` tells whether it succeeded, and has the saved item |
| `PatchAsync(id, b => b.IsConfirmed, true)` | Changes one property |
| `DeleteAsync(id)` | Deletes an item |

The client sends the requests as the current user, so the API checks the permissions. It shows the errors itself: the
validation ones next to the fields, the others as messages.

An endpoint of your own controller is called by the `HttpClient` of the admin panel, injected as usual.

## Access

The page is protected by `[Authorize(Policy = ...)]`. A part of a page is hidden by `AuthorizeView`:

```razor
<AuthorizeView Policy="@BookingPermissions.Manage" Context="authorization">
  <CreateActionButton Text="Create booking" Url="/bookings/create" />
</AuthorizeView>
```

The policies of Platformus are named by their permissions (`Permissions.ContentView`). Your own ones are registered in
the [module](../extending/modules.md#an-admin-module).

> [!IMPORTANT]
> The admin panel runs in the browser, so its checks only hide what the user doesn’t need. The data is protected by the
> [policies of the API](../access/permissions.md#your-own-api).

## See also

- [Admin lists](lists.md) and [Admin forms](forms.md)
- [Menu, widgets, and brand](menu-widgets-and-brand.md)
- [Components](components.md)
