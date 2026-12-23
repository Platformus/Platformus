# FAQ

The questions about what Platformus is and how to use it. The errors are in [Common problems](common-problems.md).

## Choosing Platformus

### Is it a headless CMS or a website builder?

A headless CMS with an optional website. The API gives the content to any frontend (Next.js, a mobile app, another
service), and the website module renders the pages by Razor views right in the same application. A project can use both,
e.g. a site and a mobile app on the same content. There is no visual page builder: the pages are written by a developer.

### Do I need to know Blazor?

Only to write your own pages of the admin panel. The content (the classes, the objects, the menus, the forms) is managed
without code, and the website is ordinary ASP.NET Core MVC.

### Can I add it to an existing application?

Yes, it’s a set of packages: the tables are added to your database context, and the middleware to your `Program.cs`. See
[Installation](../getting-started/installation.md#into-an-existing-application).

### Which databases are supported?

Any relational provider of Entity Framework Core: SQLite, SQL Server, PostgreSQL, MySQL, and others. See
[Database](../configuration/database.md).

### Is it free?

Yes, it’s open source under the Apache License 2.0. The library that resizes the images, ImageSharp, has its own
license, see [License](../about/license.md).

## The content

### When should I use classes, and when my own entities?

Classes are for the content that the editors describe and change themselves (pages, posts, reviews). Entities are for
the data with its own rules, relations, or a lot of rows (orders, bookings). See
[Extending the server](../extending/overview.md#a-class-or-an-entity).

### How do I move the classes from the development to the production?

Export them to a file and import it there. Only what’s missing is created, so it can be repeated. See
[Moving the data model](../content/data-model-import.md).

### How do I move the content of an old site?

By a small importer that uses the services or the API, see [Importing content](../recipes/importing-content.md).

### Is there a history of the changes?

No, an object has only its last version, and the times of its creation and its last change. Back up the database, see
[Database](../configuration/database.md#backups).

### Can the site be in several cultures?

In any number of them. They are added in **Configuration → Cultures**, see [Localization](../content/localization.md).

## The users

### Can the visitors register?

Platformus has no registration of its own, as its users are the team. An app adds it with a few classes, see
[Registration of the users](../recipes/registration.md).

### Can an editor manage only the blog?

Yes, each class has its own permissions, see [Permissions](../access/permissions.md).

### Can I use my own authentication?

For your site, yes: the scheme of Platformus isn’t the default one, so the cookies of your customers work next to it.
The admin panel works with the users of Platformus.

## The admin panel

### Which languages is it in?

English and Ukrainian, by the language of the browser.

### Can I use my own logo?

Yes, see [Menu, widgets, and brand](../admin/menu-widgets-and-brand.md#the-brand).

### Can it be on another domain?

The admin panel is served by the application at `/admin` (or at `/`, by `Admin:Path`), and uses the API of the same
host. The site of a headless project can be on any domain, and the admin panel links to it, see [Publication and
preview](../content/publication.md#preview).

## See also

- [Common problems](common-problems.md)
- [What is Platformus](../introduction/what-is-platformus.md)
