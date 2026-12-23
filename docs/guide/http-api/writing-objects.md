# Creating and changing objects

The objects are created and changed by the API as the editors do it in the admin panel: with the same checks, the same
sanitizing of the HTML, and the same events (so the caches are cleared and the webhooks are called).

## Create

```http
POST /api/v1/objects/posts?culture=en
Content-Type: application/json

{
  "url": "/blog/first-flight",
  "title": "First flight",
  "publicationDate": "2026-12-15",
  "category": 5,
  "tags": [3, 7],
  "cover": "2qlmpqh5",
  "content": "<p>...</p>",
  "isPublished": true
}
```

The response is `201 Created` with the object and its URL in the `Location` header.

If the site has several cultures, and a localizable member is required, its values are needed in all of them, so the
object is created with `culture=*`:

```http
POST /api/v1/objects/posts?culture=*
Content-Type: application/json

{ "url": "/blog/first-flight", "title": { "en": "First flight", "uk": "Перший політ" } }
```

| Value | What it is |
|---|---|
| A text, a number, a flag | As it’s returned |
| A localizable value | A text in the culture of the request, or an object by culture with `culture=*` (`{"en": "...", "uk": "..."}`) |
| A relation | The ID of the related object, or the array of the IDs |
| A file or an image | The ID of the file, or an object with it (e.g. as it’s returned), or the array of them |
| `isPublished` | The status. The object is a draft unless it’s `true` |

The files are uploaded [to the file manager](files.md) first, then the objects refer to them by their IDs.

## Replace

`PUT` replaces the whole object: the members that aren’t in the body are cleared, and the object becomes a draft unless
`isPublished` is `true`. The response is `204 No Content`.

```http
PUT /api/v1/objects/posts
Content-Type: application/json

{ "id": 42, "url": "/blog/first-flight", "title": "First flight", "isPublished": true }
```

## Update

`PATCH` changes only some of the values by a [JSON Patch](https://jsonpatch.com) document. The paths are the member
codes in camel case and `isPublished`, and the cultures of the localizable values with `culture=*`:

```http
PATCH /api/v1/objects/posts/42?culture=*
Content-Type: application/json-patch+json

[
  { "op": "replace", "path": "/title/uk", "value": "Перший політ" },
  { "op": "replace", "path": "/isPublished", "value": true }
]
```

The response is `204 No Content`. The other fields (e.g. `created`) can’t be changed.

> [!IMPORTANT]
> The content type must be `application/json-patch+json`. A request with `application/json` doesn’t match the endpoint,
> so it’s `404 Not Found` (or `415 Unsupported Media Type` without the website module).

## Delete

```http
DELETE /api/v1/objects/posts/42
```

The object is deleted with the relations of the other objects to it.

## The users who don’t manage the content

A method can be open to anyone (e.g. POST of the comments of a blog), but such a user isn’t an editor, so:

- the objects they create are drafts (`isPublished` is ignored), for an editor to check and publish;
- they can update and delete only the published objects, and can’t change the status;
- they can’t set the files.

> [!TIP]
> For the forms of the visitors (e.g. the comments or the orders), the forms of Platformus are usually handier: they
> have the captcha, the protection against the bots, and the handlers (e.g. an email and a new object at once).

## Validation

The values are checked by the parameters of their members: required, the length, the range, the options, the extensions,
a unique and valid URL. A value of a member that isn’t in the class is an error too. An invalid value is
`400 Bad Request` with the errors by the member codes:

```json
{
  "status": 400,
  "errors": {
    "title": ["Title: The value is required."],
    "url": ["Url: The URL is already used by another object."]
  }
}
```

## See also

- [Managing files](files.md)
- [Errors](errors.md)
- [Forms](../content/forms.md)
