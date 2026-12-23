# Getting objects

The objects are got as a list of a class, one by its ID, or one by its URL. All the requests of this page need the GET
method of the class to be [open](../content/classes.md#the-api) to the user.

## A list

```http
GET /api/v1/objects/posts?sort=-publicationdate&offset=0&limit=10&culture=en
```

| Parameter | What it does | Example |
|---|---|---|
| `sort` | The members (or `id`, `created`, `modified`) to sort by, `-` for the descending order. By ID if not set | `sort=-publicationdate,title` |
| `offset` | The number of the objects to skip | `offset=20` |
| `limit` | The maximum number of the objects, 1000 if not set, and it can’t be greater | `limit=10` |
| `culture` | The culture of the localizable values, `*` for all of them, the current one if not set | `culture=uk` |
| `include` | The relations whose related objects are returned instead of their IDs | `include=category,tags` |
| `fields` | The members and fields to return, all of them if not set | `fields=title,url,cover` |
| `{key}.{condition}` | The filters, see [Filtering objects](filtering.md) | `category.equals=5` |

The codes of the members are in lowercase here, as the parameters are compared ignoring case. The values in the response
are still in camel case (`publicationDate`).

The lists (`sort`, `include`, `fields`) are comma-separated or repeated (`include=category&include=tags`).

The paging is in the headers of the response:

```http
HTTP/1.1 200 OK
Paging-Total-Count: 37
Paging-Offset: 0
Paging-Limit: 10
```

A class with more than 1000 objects is got page by page, until `offset` reaches `Paging-Total-Count`. A greater `limit`
is `400 Bad Request`. The maximum is the same for all the resources of the API, and it’s changed after `AddPlatformus`:

```csharp
builder.Services.Configure<MagicalizerOptions>(options => options.MaxLimit = 5000);
```

> [!NOTE]
> The admin panel gets some of its lists (e.g. the classes and the roles) with the limit of 1000, so don’t make
> the maximum smaller.

## An object

```http
GET /api/v1/objects/posts/42?include=category,tags&culture=en
```

It takes `culture`, `include`, and `fields` as the list does, and `preview` (see below).

## An object by its URL

A site with its own routing gets the page of any URL by one request, without knowing its class:

```http
GET /api/v1/objects?url=/blog/first-flight&culture=en
```

The `classCode` of the object tells which template shows it. The object is returned if the user can get the objects of
its class, as by the GET method of the class, so a page of a class that isn’t open to the visitors isn’t found.

## Related objects

The relations are the IDs of the related objects by default. `include` returns the objects themselves:

```http
GET /api/v1/objects/posts/42?include=category,tags
```

```json
{
  "id": 42,
  "title": "First flight",
  "category": { "id": 5, "classCode": "Category", "name": "News" },
  "tags": [
    { "id": 3, "classCode": "Tag", "name": "Space" },
    { "id": 7, "classCode": "Tag", "name": "Rockets" }
  ]
}
```

The user must be able to get the objects of the included classes, otherwise the whole request is `403 Forbidden` (“The
related objects can't be included.”), so open GET of both classes.

## Only some fields

`fields` returns only the members that are needed, and the others aren’t even loaded from the database, e.g. for the
cards of a list without the bodies of the posts:

```http
GET /api/v1/objects/posts?fields=title,url,cover,publicationdate&limit=10
```

The ID, the class code, and the included relations are always returned.

## Cultures

The localizable values are in the culture of the `culture` parameter, or of the request (see
[Localization](../content/localization.md)). `culture=*` returns the localizable values as the objects by culture:

```json
{ "id": 42, "title": { "en": "First flight", "uk": "Перший політ" } }
```

## Drafts and preview

The drafts are returned only to the users who can manage the objects of the class. The others get them only with the
token of the preview, issued to the ones who can manage them:

```http
GET /api/v1/objects/posts/42/preview-token
GET /api/v1/objects?url=/blog/first-flight&preview=1798015045.aQfk...
```

See [Publication and preview](../content/publication.md).

## See also

- [Filtering objects](filtering.md)
- [Errors](errors.md)
- [Caching responses](caching.md)
