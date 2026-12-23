# Endpoints

A frontend, a mobile app, or another service gets the content by the REST API, and can create and change it too. It’s
the same API the admin panel works with, so whatever is done there can be done by your code.

## The objects of the classes

| Request | What it does |
|---|---|
| `GET /api/v1/objects/{slug}` | Gets the objects of a class, filtered, sorted, and paged |
| `GET /api/v1/objects/{slug}/{id}` | Gets an object |
| `GET /api/v1/objects?url=/about` | Gets the object of a URL, whatever its class is |
| `GET /api/v1/objects/{slug}/{id}/preview-token` | Gets the token of the preview of an object |
| `POST /api/v1/objects/{slug}` | Creates an object |
| `PUT /api/v1/objects/{slug}` | Replaces an object (its ID is in the body) |
| `PATCH /api/v1/objects/{slug}/{id}` | Updates an object by a JSON Patch document |
| `DELETE /api/v1/objects/{slug}/{id}` | Deletes an object |

`{slug}` is the slug of the class (e.g. `posts`).

## The other resources

| Path | What it is |
|---|---|
| `/api/v1/menus`, `/menu-items` | The [menus](menus-and-forms.md) |
| `/api/v1/forms`, `/fields`, `/field-options`, `/form-handlers` | The [forms](menus-and-forms.md) |
| `/api/v1/form-submissions` | The [submissions](menus-and-forms.md#submitting-a-form) of the forms |
| `/api/v1/files` | The [files and folders](files.md) of the file manager |
| `/api/v1/classes`, `/members`, `/class-api-methods` | The data model |
| `/api/v1/data-model` | The [export and import](../content/data-model-import.md) of the data model |
| `/api/v1/cultures` | The cultures of the content |
| `/api/v1/access-tokens`, `/profile` | The [login](authentication.md) and the current user |
| `/api/v1/users`, `/credentials`, `/roles`, `/permissions`, `/user-roles`, `/role-permissions` | The [access](../access/users-and-roles.md) |
| `/api/v1/configurations`, `/variables` | The [configurations](../configuration/configurations.md) |

These resources, and [your own entities](../extending/entities.md), are created by
[Magicalizer](https://docs.magicalizer.net/), so they all have the same CRUD, filtering (`name.contains=Neil`), sorting
(`sort=-created`), paging (`offset`, `limit`), and inclusion (`include=userroles.role`). E.g. the roles with their
permissions:

```http
GET /api/v1/roles?include=rolepermissions.permission&sort=name
```

## Who can call them

Nothing is open to anonymous users by default. A method of the objects is opened for each class in the admin panel, for
anyone or by a policy, see [Classes](../content/classes.md#the-api). The other resources are opened in the code, by
extending their policies, see [Permissions](../access/permissions.md). The users and the API keys with the permissions
can always call them.

## The format of an object

An object is a JSON object of its fields and the values of its members, by their codes in camel case:

```json
{
  "id": 42,
  "classCode": "Post",
  "isPublished": true,
  "created": "2026-12-15T10:00:00Z",
  "modified": "2026-12-15T12:30:00Z",
  "url": "/blog/first-flight",
  "title": "First flight",
  "publicationDate": "2026-12-15T00:00:00",
  "category": 5,
  "tags": [3, 7],
  "cover": {
    "id": "2qlmpqh5",
    "name": "cover.jpg",
    "url": "https://www.example.com/files/2qlmpqh5/cover.jpg",
    "contentType": "image/jpeg",
    "size": 183442,
    "alt": "The rocket on the launch pad"
  },
  "content": "<p>...</p>"
}
```

The values of each type are described in [Member types](../content/member-types.md).

## See also

- [Getting objects](getting-objects.md), [Filtering](filtering.md), and
  [Creating and changing objects](writing-objects.md)
- [Authentication](authentication.md)
- [A headless backend](../getting-started/headless-backend.md)
