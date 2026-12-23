# Menu, widgets, and brand

The admin module adds the menu items and the widgets of the home page, and the configuration sets the name and the logo.

## Menu items

```csharp
public override Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
{
  return Task.FromResult<IEnumerable<NavElement>>([
    new NavItem {
      Code = "Restaurant",
      Icon = "shop",
      Label = "Restaurant",
      Position = 150,
      Items = [
        new NavItem { Url = "/bookings", Icon = "calendar-check", Label = "Bookings", Position = 10, Policy = BookingPermissions.View },
        new NavSeparator { Position = 15 },
        new NavItem { Url = "/tables", Icon = "grid", Label = "Tables", Position = 20, Policy = BookingPermissions.Manage }
      ]
    },
    new NavItem {
      Code = NavItemCodes.Configuration,
      Items = [new NavItem { Url = "/halls", Icon = "building", Label = "Halls", Position = 605, Policy = BookingPermissions.Manage }]
    }
  ]);
}
```

| Property | What it is |
|---|---|
| `Url` or `Items` | A link, or a dropdown with the nested items |
| `Icon` | A [Bootstrap icon](https://icons.getbootstrap.com) |
| `Label` | The text |
| `Position` | The order among the items of all the modules |
| `Policy` | The item is shown only to the users who satisfy it. A dropdown without visible items is hidden |
| `Code` | The dropdowns with the same code are merged. So the module above adds **Halls** to **Configuration** of Platformus |

A class joins a dropdown by its **Group**: the classes with the group “Restaurant” are in the same dropdown as the
bookings, so the editors don’t see the difference.

![A dropdown with a group of classes](../../images/screenshots/admin-menu-groups.png)

## Home page widgets

A widget is a card on the home page: the new bookings, the latest orders, a summary of the day.

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Widgets/BookingsWidget.razor)]

It’s added by the module:

```csharp
public override IEnumerable<HomePageWidget> HomePageWidgets => [
  new HomePageWidget { Type = typeof(BookingsWidget), Position = 100 }
];
```

- The widgets of all the modules are in the order of their positions.
- `HomePageWidgetBase` loads the data once, by `LoadAsync`. A widget has no page to protect it, so it checks the
  permission itself and sets `IsHidden`.
- `ListCard` is a list with a link to all the items. Any other markup works too.

![The home page with a widget](../../images/screenshots/admin-bookings-widget.png)

## The brand

The admin panel can show the name and the logo of the client instead of the ones of Platformus. They are in
`wwwroot/appsettings.json` of the admin project:

```json
"Brand": {
  "Name": "Pizza Express",
  "LogoUrl": "/images/logo.svg"
}
```

## See also

- [Admin pages](pages.md)
- [Classes](../content/classes.md#the-menu-of-the-admin-panel) in the menu
- [Settings reference](../configuration/settings.md#the-admin-panel)
