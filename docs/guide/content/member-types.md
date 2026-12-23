# Member types

The type of a member tells how its values are edited in the admin panel, how they are stored, checked, filtered, and
sorted, and what they are in the API and the views. There are 13 built-in types, and the modules can add their own.

![The member types in the form of a member](../../images/screenshots/admin-member-create.png)

## The types

| Type | ID | The value in the API | Localizable | Several values | Title | Filter | Sort |
|---|---|---|:-:|:-:|:-:|:-:|:-:|
| Boolean flag | `booleanFlag` | `true` or `false` | | | | ✓ | ✓ |
| Integer number | `integerNumber` | `42` | | | | ✓ | ✓ |
| Decimal number | `decimalNumber` | `19.99` | | | | ✓ | ✓ |
| Single line plain text | `singleLinePlainText` | `"Hello"` | ✓ | | ✓ | ✓ | ✓ |
| Multiline plain text | `multilinePlainText` | `"Line 1\nLine 2"` | ✓ | | ✓ | ✓ | ✓ |
| HTML | `html` | `"<p>Hello</p>"` | ✓ | | | | |
| URL | `url` | `"/blog/hello"` | | | ✓ | ✓ | ✓ |
| Choice | `choice` | `"Red"` (or `["Red", "Blue"]`) | | ✓ | | ✓ | ✓ |
| Date | `date` | `"2026-12-15T00:00:00"` | | | | ✓ | ✓ |
| Date and time | `dateTime` | `"2026-12-15T18:30:00Z"` | | | | ✓ | ✓ |
| File | `file` | a file (or an array of them) | | ✓ | | | |
| Image | `image` | a file (or an array of them) | | ✓ | | | |
| Relation | `relation` | an object (or an array of them) | | ✓ | | ✓ | |

A member with several values can’t be sorted by. The objects are sorted by its values only if it has one.

## Parameters

| Parameter | Types | What it does |
|---|---|---|
| Required | all except the flag and HTML | A value (or a related object) is required |
| Max length | the texts | The maximum number of characters |
| Min value, max value | the numbers | The range of the values |
| Values: single or multiple | choice, file, image, relation | Whether there can be several values (e.g. the tags) or one (e.g. the category) |
| Max count | choice, file, image, relation | The maximum number of the values |
| Options | choice | The options, one per line, in the order they are offered |
| Extensions | file | The allowed extensions, e.g. `pdf, docx` (any if not set) |
| Width, height | image | The size of the images the design needs, stored with the member (the images aren’t checked or resized) |
| Folder | file, image | The folder of the file manager the uploaded files are moved to when the object is saved. They are private in a private folder |
| Subfolder | file, image | The subfolder of the uploaded files, e.g. `{objectId}` or `{yyyy}/{MM}` (the ID of the object and the date it’s saved) |
| Class | relation | The class of the related objects (the same class too, e.g. the parent category) |

![The parameters of an image member](../../images/screenshots/admin-member-image.png)

## Text and HTML

The plain texts are shown as they are, so a view encodes them (Razor does it by default). The HTML is edited with
TinyMCE and is saved sanitized: without the scripts, the event attributes, the `javascript:` links, the forms, and the
iframes of other hosts. The formatting (the headings, the lists, the tables, the inline styles, and
the CSS classes) is kept, so a view shows it with `Html.Raw`. The classes are the ones of the site that shows the HTML
(e.g. `class="btn btn-primary"` with Bootstrap), so another frontend needs them too.

The embedded videos of YouTube and Vimeo are allowed by default. Other hosts of the iframes are allowed in the
configuration (they replace the default ones):

```json
"HtmlValues": {
  "IframeHosts": [ "www.youtube.com", "player.vimeo.com", "www.google.com" ]
}
```

## URL

The URL of an object makes it a page: the website and the frontends find the object by it (e.g.
`GET /api/v1/objects?url=/about`). A URL is unique among all the objects, starts with a slash, and doesn’t end with one
(except the root, `/`), without spaces, `?`, and `#`.

## Dates

- **Date** is a day of the calendar without the time and the time zone (e.g. a birthday), returned as the midnight.
- **Date and time** is a moment: it’s set with an offset or `Z` (e.g. `2026-12-15T20:30:00+02:00`), stored in UTC, and
  returned with `Z`. A time without an offset is invalid, so the local time of the server isn’t taken for UTC.

## Files and images

The values are the files of the file manager: chosen from it or uploaded with the object. The API returns a file with
its `id`, `name`, `url`, `contentType`, `size`, and `alt` (the alternative text, in the culture of the request), and
saves it by its `id`. A view gets it as an object with these properties, or as its URL if the property is a `string`:

```csharp
public class ProductViewModel
{
  public ImageViewModel? Photo { get; set; }   // the file
  public string? Manual { get; set; }          // the URL of the file
}
```

The image tag helper of the website renders an image with its [sizes](../website/images.md).

## Relations

A relation refers to the objects of a class: the category of a post, its tags, the related products. The editors choose
the objects in a selector, and the order of several ones is kept. The API returns the IDs of the related objects, or the
objects themselves with `include` (e.g. `include=category,tags`), if the user can get the objects of their classes. A
view model gets them as the objects of its own types:

```csharp
public class PostViewModel
{
  public CategoryViewModel? Category { get; set; }
  public IEnumerable<TagViewModel>? Tags { get; set; }
}
```

The page of an object in the admin panel shows the reverse relations too (e.g. the posts of a category).

## See also

- [Objects](objects.md)
- [Filtering objects](../http-api/filtering.md), the conditions of each type
- [Your own member types](../extending/member-types.md)
