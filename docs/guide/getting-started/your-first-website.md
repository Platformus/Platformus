# Your first website

This tutorial adds articles to the website created in [Installation](installation.md): the editors write them in the
admin panel, and the website shows each one at its own URL. It takes three steps: describe the content (a class),
write it (the objects), and show it (a view).

## 1. Describe the articles

Open **Configuration → Classes** in the admin panel. The new website has one class, “Page”, the one of the welcome page:

![The classes of the new website](../../images/screenshots/admin-classes.png)

Create a class for the articles:

| Field | Value | What it’s for |
|---|---|---|
| Name | Article | The name in the admin panel |
| Plural name | Articles | The name of the list and the menu item |
| Code | `Article` | The name of the class in the code, e.g. of its view (see below). It’s filled in by the name |
| Slug | `articles` | The path of the API (`/api/v1/objects/articles`). It’s filled in by the plural name |
| Icon | `newspaper` | A [Bootstrap icon](https://icons.getbootstrap.com) of the menu item |
| Show in menu | On | The articles get their own item in the menu of the admin panel |

![The form of the new class](../../images/screenshots/admin-class-create.png)

Then add the members of the class, the fields that the editors fill in. Each member has a code (the name of its value
in the views and the API) and a type (the editor that the admin panel shows and the kind of the value it saves):

| Code | Type | Notes |
|---|---|---|
| `Url` | URL | Required. The URL of the page of the article (see below), **shown in the table** |
| `Title` | Single line plain text | Required, localized, **used as the object title** (the objects are named by it in the admin panel), **shown in the table**, and used as a filter |
| `Cover` | Image | |
| `PublicationDate` | Date | **Shown in the table**, so the list of the articles has the column |
| `Content` | HTML | The rich text editor, localized |

![A new member with the list of the member types](../../images/screenshots/admin-member-create.png)

The class with its members:

![The Article class with its members](../../images/screenshots/admin-class-article.png)

> [!NOTE]
> The website shows an object by the member of the URL type: an object with a URL is a page. That’s the only convention,
> the other members are up to you.

## 2. Write an article

The admin panel now has **Articles** in the menu. Create an article: the form has the editors of the members, in the
order of the members.

![The form of the new article](../../images/screenshots/admin-article-form.png)

- Set the URL to `/articles/hello-world`.
- Choose the cover: upload an image, or select one of the uploaded ones.
- The localizable members (with the badge of the culture) have a value in each culture of the website (see
  **Configuration → Cultures**): switch the culture at the top of the form to translate them.
- Check **Published**: a draft is shown only to the editors.

The list of the articles has the columns of the members that are shown in the table:

![The list of the articles](../../images/screenshots/admin-articles.png)

## 3. Show it on the website

Open `/articles/hello-world`: the website finds the article, but it has no view to show it with, so it answers with the
error “The class 'Article' has no template, the view '~/Views/Article.cshtml' must be added”. The view of a class is
named by its code.

Add the model of the view first. Its properties match the member codes, ignoring case, and get their values:

```csharp
namespace MyWebsite.ViewModels;

public class ArticleViewModel
{
  public string? Title { get; set; }
  public ImageViewModel? Cover { get; set; }
  public DateTime? PublicationDate { get; set; }
  public string? Content { get; set; }
}

public class ImageViewModel
{
  public string? Id { get; set; }
  public string? Name { get; set; }
  public string? ContentType { get; set; }
  public string? Alt { get; set; }
}
```

An image is a file with its name, content type, and alternative text, so the image tag helper renders it with the
right URL and sizes. A `string` property gets the URL of the file instead.

Then the view:

```cshtml
@model ArticleViewModel
@{
  ViewBag.Title = Model.Title;
}

<article class="container py-5">
  <h1>@Model.Title</h1>
  <p class="text-body-secondary">@Model.PublicationDate?.ToString("d")</p>
  <img class="img-fluid rounded my-4" image="@Model.Cover" sizes="(min-width: 1200px) 1140px, 100vw" />
  @Html.Raw(Model.Content)
</article>
```

The HTML members are sanitized when they are saved, so `Html.Raw` is safe for them.

Refresh the page:

![The article on the website](../../images/screenshots/website-article.png)

> [!TIP]
> A view doesn’t need a model type: `Model["Title"]` gets a value by the member code too. The model types are handier
> for the IntelliSense and the related objects.

## What you’ve got

- The editors write the articles in the admin panel, in every culture, with the drafts and the publication.
- The website shows them at their URLs, caches the pages, and adds them to the sitemap.
- The API serves them too (`/api/v1/objects/articles`), once its GET method is enabled for the class, see
  [A headless backend](headless-backend.md).

## Next

- [A headless backend](headless-backend.md)
- [Your first module](your-first-module.md)
- [Pages and views](../website/pages-and-views.md)
