# Menus

A menu is a tree of links that the editors change themselves: the main menu of a site, the links of its footer, the
sections of a mobile app. The menus are in **Content → Menus**, are available by the API, and are rendered by the
built-in website.

![A menu with its nested items](../../images/screenshots/admin-menus.png)

## A menu

| Field | Example | What it’s for |
|---|---|---|
| Name | Main menu | The name in the admin panel |
| Code | `Main` | The unique name the site finds the menu by |
| Maximum nesting level | 3 | How deep the items can be nested: 1 for a flat list (e.g. the links of a footer). It’s 3 by default |

## The items

| Field | Example | What it’s for |
|---|---|---|
| Name | Blog | The text of the link, in each culture |
| URL | `/blog` | A page of the site, or another site (`https://…`). It can be empty, e.g. for an item that only opens its nested ones |

An item is added to the menu, or to another item by its **+** button. Drag the items to change their order.

The URLs of the pages are without the culture (`/blog`, not `/uk/blog`): the built-in website adds it, if the URLs of
the site start with it.

> [!NOTE]
> The items aren’t connected to the objects: if the URL of a page is changed, change it in the menu too.

## Showing a menu

- On the built-in website: `<vc:menu code="Main" />`, see [Showing menus and forms](../website/menus-and-forms.md).
- On another frontend: `GET /api/v1/menu-items`, see [Getting menus and forms](../http-api/menus-and-forms.md) of the API.

The cached pages and API responses are cleared when a menu is changed.

## Permissions

The menus are viewed and managed with the general content permissions, `Content.View` and `Content.Manage`. The
permissions of a class (e.g. of the authors of a blog) don’t give access to them.

## See also

- [Forms](forms.md)
- [Localization](localization.md)
