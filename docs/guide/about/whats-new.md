# What’s new

## 6.0

Platformus 6.0 is a simple headless CMS for .NET developers: a ready admin panel and an API for your websites and apps,
built on ASP.NET Core, Entity Framework Core, Blazor, and Bootstrap.

### Content

- A dynamic content model: the classes and their members are made in the admin panel and stored in the database, with
  13 member types (texts, HTML, numbers, dates, choices, files, images, relations, and more) and the types of the
  modules.
- Localization of the members in any number of cultures, drafts, and the previews of the drafts by temporary links.
- The menus and the forms, with the email and object handlers, the handlers of your own, and the captcha (Cloudflare
  Turnstile, Google reCAPTCHA).
- The export and the import of the data model.

### API

- The content API of each class: filtering, sorting, paging, the inclusion of the related objects, the fields, and the
  cultures, the access per method and class (anyone, a permission, or a policy), and the OpenAPI description of each
  class.
- Users, roles, permissions (also per class), the access and refresh tokens, and the API keys.
- The cache of the responses with the ETags, cleared by the changes of the content.
- Events and the webhooks signed with HMAC.

### Admin panel

- A Blazor WebAssembly app with Bootstrap, the light and the dark theme, in English and Ukrainian.
- Your own pages, menu items, home page widgets, and member type editors from the ready components.
- The file manager with the folders, the alternative texts, and the private files.

### Files

- The delivery of the files with the resizing and cropping of the images on the fly, the presets and the signed URLs,
  in the same application or a separate one.
- The private files by the URLs with the tokens.
- The storage in the file system, Amazon S3 (and the compatible services), or Azure Blob Storage.

### Website

- An ASP.NET Core MVC website rendered from the objects by the views of their classes, with the image tag helper, the
  menus and the forms, the sitemap, the RSS feeds, the multilingual URLs, and the output cache.

### Extending

- The modules of the server and the admin panel, your own entities with the API built by
  [Magicalizer](https://magicalizer.net), the configurations edited in the admin panel, and the template
  (`dotnet new platformus`).

## See also

- [What is Platformus](../introduction/what-is-platformus.md)
- [Your first website](../getting-started/your-first-website.md)
