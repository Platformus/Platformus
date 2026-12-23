# Classes

A class is a type of content: a blog post, a product, a team member, the home page. It describes what its objects have
(the [members](members.md)), how the admin panel shows them, and who can get them by the API. The classes are edited in
**Configuration → Classes** by the users with the **Manage data model** permission, so the data model changes without a
deployment.

![The list of the classes](../../images/screenshots/admin-classes-list.png)

## The fields

| Field | Example | What it’s for |
|---|---|---|
| Name | Blog post | The name of an object of the class |
| Plural name | Blog posts | The name of the list of the objects (e.g. in the menu) |
| Code | `BlogPost` | The unique name in the code: the view of the website (`Views/BlogPost.cshtml`), the `classCode` of the API, the permissions |
| Slug | `blog-posts` | The unique segment of the URLs of the objects in the API (`/api/v1/objects/blog-posts`) and in the admin panel |
| Show in menu | On | Whether the class has an item in the menu of the admin panel |
| Icon | `journal-text` | A [Bootstrap icon](https://icons.getbootstrap.com) of the menu item |
| Group | Blog | The dropdown of the menu the class is in, or none for a separate item |
| Position | 10 | The order of the class in its group (the ones without positions are the last) |

![The form of a class](../../images/screenshots/admin-class-form.png)

> [!TIP]
> Keep the codes and the slugs stable: the code is the name of the view and of the permissions, and the slug is in the
> URLs of the frontends that use the API.

## The menu of the admin panel

The classes the editors work with are shown in the menu, and the ones that are only parts of other content are hidden
(e.g. the categories of the posts can be found by the posts, or vice versa). The classes of a group are one dropdown of
the menu. A group with the same name as a section of the admin panel (e.g. **Content**) joins its dropdown.

![The classes in the menu of the admin panel, grouped](../../images/screenshots/admin-menu-groups.png)

## Singletons

A singleton class has the only object: the home page, the contacts, the settings of the footer. Choose **Objects: One**
in the form of the class. The admin panel opens the object instead of a list, and another one can’t be created. A
singleton has no plural name, so its menu item shows its name, and it’s always in the menu, as it can’t be reached
another way.

![The object of a singleton (the home page)](../../images/screenshots/admin-singleton.png)

## The API

The objects of a class are got and changed by the [HTTP API](../http-api/overview.md) at its slug. Who can call each
method is chosen on the page of the class:

| Method | What it does |
|---|---|
| GET | Gets the objects (e.g. for a frontend) |
| POST | Creates an object (e.g. a comment of a visitor) |
| PUT | Replaces an object, or changes a part of it (PATCH too) |
| DELETE | Deletes an object |

- **By permission** (the default): only the users with the permission of the class (see below), e.g. the editors, or
  another app with an API key.
- **Anyone**: the anonymous users too, e.g. for a public site.
- **By policy**: also the users that satisfy an authorization policy of the application, by its name (e.g. the customers
  who are logged in).

![The API methods of a class](../../images/screenshots/admin-class-api.png)

The users with the permissions always have access, whatever is chosen. The drafts are returned only to the ones who can
manage the objects (see [Publication and preview](publication.md)).

## Permissions

Each class gets two permissions of its own, created and deleted with it:

| Permission | What it allows |
|---|---|
| `Content.{Code}.View` (e.g. `Content.BlogPost.View`) | To view the objects of the class, the drafts included |
| `Content.{Code}.Manage` (e.g. `Content.BlogPost.Manage`) | To create, edit, publish, and delete them (includes viewing) |

The general **Content** permissions (`Content.View` and `Content.Manage`) include the ones of all the classes. So a role
can manage all the content, or only the posts (e.g. a role of the authors of the blog).

![A role with the permissions of a class](../../images/screenshots/admin-role-class.png)

## Deleting a class

A class is deleted with its members and objects, and the relations of other objects to them. The relation members of
other classes that relate to it stay without a related class (and without values), until another class is set.

> [!WARNING]
> It can’t be undone. [Export](data-model-import.md) the class before deleting it if you might need it again: the
> export has the data model, not the objects.

## See also

- [Members](members.md) and [Member types](member-types.md)
- [Permissions](../access/permissions.md)
- [Your first website](../getting-started/your-first-website.md), a class step by step
