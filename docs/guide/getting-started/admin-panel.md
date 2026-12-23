# The admin panel

The admin panel is a Blazor WebAssembly app at `/admin`. It is built from the admin modules of the application, so it
shows only what the application has, and only what the user is allowed to see.

![The menu of the admin panel](../../images/screenshots/admin-menu.png)

## Content

The classes that are shown in the menu are the menu items of their own (grouped by their **Group**, if any). Each one
opens the list of its objects, with the search, the filters of the filterable members, and the sorting.

The **Content** menu has the parts of the website that aren’t classes:

- **Menus**: the menus of the website or the app, with the nested items, in each culture.
- **Forms**: the forms (e.g. the contact one), with their fields and handlers (an email, a new object, or your own one).

![A menu with its items](../../images/screenshots/admin-menus.png)

![The forms with their fields](../../images/screenshots/admin-forms.png)

## Files

The file manager keeps the images and the documents of the content, in folders. The image and file members choose them
from here, or upload new ones.

![The file manager](../../images/screenshots/admin-files.png)

## Access

- **Users**: the people who log in, with their credentials (e.g. the email and the password, or an API key for another
  app).
- **Roles**: the sets of the permissions given to the users (e.g. the editors can manage the content but not the
  classes).

![The users](../../images/screenshots/admin-users.png)

![A role with its permissions](../../images/screenshots/admin-role-class.png)

## Configuration

- **Classes**: the data model, the classes and their members, see [Classes](../content/classes.md).
- **Cultures**: the languages of the content. The localizable members have a value in each of them.
- **Configurations**: the settings of the application edited in the admin panel (e.g. the SMTP server), read by the
  application as an ordinary `IConfiguration`.

![The cultures](../../images/screenshots/admin-cultures.png)

![A configuration with its variables](../../images/screenshots/admin-configurations.png)

## Profile

The menu with the name of the user has their profile: the name, and the change of the email and the password.

![The profile of the user](../../images/screenshots/admin-account.png)

## The look

The admin panel is built with Bootstrap, has the light and the dark themes, and is translated to English and
Ukrainian.

![The admin panel in the dark theme](../../images/screenshots/admin-dark.png)

## Next

- [Your first website](your-first-website.md)
- [Classes](../content/classes.md)
- [Extending the admin panel](../admin/pages.md)
