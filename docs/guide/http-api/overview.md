# HTTP API

Everything in the admin panel is available by the REST API too, as the admin panel works with it itself: the content, the
files, the users, and the configurations. So a frontend or a mobile app shows the content, a script imports it, and
another service manages the users.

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
| `/api/v1/access-tokens`, `/profile`, `/account` | The [login](authentication.md) and the current user |
| `/api/v1/users`, `/credentials`, `/roles`, `/permissions`, `/user-roles`, `/role-permissions` | The [users and roles](other-resources.md#example-a-user-of-another-app) |
| `/api/v1/configurations`, `/variables` | The [configurations](../configuration/configurations.md) |

These resources, and [your own entities](../extending/entities.md), all work the same way, see
[Users, roles, and other resources](other-resources.md). The objects of the classes have their own rules, as their
members are created in the admin panel.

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

- [Authentication](authentication.md) and [Errors](errors.md)
- [Getting objects](getting-objects.md)
- [Users, roles, and other resources](other-resources.md)
- [A headless backend](../getting-started/headless-backend.md)
