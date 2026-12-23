# Objects

An object is a piece of content of a class: a post, a product, the home page. It has the values of the members of its
class and a few fields of its own:

| Field | In the API | What it is |
|---|---|---|
| ID | `id` | The number of the object |
| Class | `classCode` | The code of its class (e.g. to pick the template of a frontend) |
| Status | `isPublished` | Published or a draft (see [Publication and preview](publication.md)) |
| Created | `created` | When it was created (UTC), set by the server |
| Modified | `modified` | When its values or its status were changed last (UTC), set by the server |

## The list

The menu item of a class opens the list of its objects: the columns of the members that are in the table, the status,
and the times. The list is filtered by the status and the filterable members (the search box filters by the first of
them that can be a title, e.g. the name), sorted by the columns, and paged.

![The list of the objects](../../images/screenshots/admin-objects.png)

Select several objects to publish, unpublish, duplicate, or delete them at once.

## The page of an object

The page shows the values of the object, its status, and the actions:

- **Edit** opens the form.
- **Publish** and **Unpublish** change the status.
- **Duplicate** creates a copy of the object as a draft (e.g. a new product like an existing one). A URL is unique, so
  change it in the copy before publishing it.
- **Open** opens the page of the object on the website (an object with a URL), the preview if it’s a draft.

![The page of an object](../../images/screenshots/admin-object-view.png)

The page also links to the objects that relate to this one (e.g. the comments of a post): the lists of
their classes, filtered by it.

## The form

The form has the editors of the members, in the order of the members, with their checks: a required value, the length
of a text, the range of a number, the options of a choice, the extensions of a file, a unique and valid URL. The
localizable values have a value in each culture (see [Localization](localization.md)).

![The form of an object](../../images/screenshots/admin-object-form.png)

The images and the files are chosen from the file manager or uploaded right in the form. The uploaded ones are moved to
the folder of the member (and its subfolder, e.g. by the ID of the object) when the object is saved.

![Choosing an image in the form](../../images/screenshots/admin-image-select.png)

The related objects are chosen in a selector, with the search.

![The selector of the related objects](../../images/screenshots/admin-relation-select.png)

## In the code

The objects are got and saved by [`ObjectService`](../extending/services.md#the-objects) as the values (the way the API
returns them) or as the instances of your own types, whose properties match the member codes ignoring case:

```csharp
public class Post
{
  public int Id { get; set; }
  public bool IsPublished { get; set; }
  public string? Title { get; set; }
  public DateTime? PublicationDate { get; set; }
  public Category? Category { get; set; }
}
```

A relation property gets the related object (or its ID if it’s an `int`), a collection gets several ones, a file
property gets the file (or its URL if it’s a `string`). The objects of the API, the website, and the services are the
same objects, so the editors, the frontends, and your code always see the same content.

## See also

- [Publication and preview](publication.md)
- [Getting objects](../http-api/getting-objects.md) by the API
- [Lists](../website/lists.md) on the website
- [Importing content](../recipes/importing-content.md)
