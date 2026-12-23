# Users, roles, and other resources

The users, the roles, the menus, the forms, the files, the cultures, and the configurations are ordinary resources, as
[your own entities](../extending/entities.md) are. All of them are created by
[Magicalizer](https://docs.magicalizer.net/), so once you know one, you know the others. The full list is in
[HTTP API](overview.md#the-other-resources).

## The requests

| Request | What it does | The response |
|---|---|---|
| `GET /api/v1/roles` | Gets the list | `200` |
| `GET /api/v1/roles/2` | Gets one by its ID | `200` |
| `POST /api/v1/roles` | Creates one | `201` with it, and its URL in `Location` |
| `PUT /api/v1/roles` | Replaces one, its ID is in the body | `204` |
| `PATCH /api/v1/roles/2` | Changes some properties by a JSON Patch document | `204` |
| `DELETE /api/v1/roles/2` | Deletes one | `204` |

A few resources are different:

- The permissions, the credential types, and the field types are read-only.
- The links between two resources (`user-roles`, `role-permissions`, `class-api-methods`) have two IDs in the path:
  `/api/v1/user-roles/{userId}/{roleId}`.
- A file is uploaded as `multipart/form-data`, see [Managing files](files.md).

The content type of `PATCH` is `application/json-patch+json`, a request with `application/json` is `404 Not Found`:

```http
PATCH /api/v1/variables/101
Content-Type: application/json-patch+json

[{ "op": "replace", "path": "/value", "value": "smtp.example.com" }]
```

## Getting a list

```http
GET /api/v1/users?name.startswith=N&sort=-created&offset=0&limit=20&include=userroles.role
```

| Parameter | What it does |
|---|---|
| `{property}.{condition}` | Filters by a property, with the [conditions](filtering.md#conditions) of the objects |
| `sort` | Sorts by the properties, `-` for the descending order |
| `offset`, `limit` | The page, up to 1000 (see [Getting objects](getting-objects.md#a-list)). The total number is in the `Paging-Total-Count` header |
| `include` | The related resources to return, with their own ones after a dot |

A filter can go deeper than the resource itself. A property of a related one is reached by its path, and the elements of
a collection by `any` or `none`:

```http
# The variables of the SMTP configuration
GET /api/v1/variables?configuration.code.equals=Smtp

# The users with the role “Administrator”
GET /api/v1/users?userroles.any.role.code.equals=Administrator
```

All the possibilities are in [Filtering](https://docs.magicalizer.net/guide/http-api/filtering.html) of Magicalizer.

## Related resources

A related resource is an object with its ID, not the ID alone. It’s returned with the other properties only if it’s
included, and a collection that isn’t included is `null`:

```json
{
  "id": 101,
  "configuration": { "id": 101, "name": null, "code": null },
  "name": "Host",
  "code": "Host",
  "value": ""
}
```

It’s sent the same way, and only the ID matters: `"configuration": { "id": 101 }`.

> [!WARNING]
> The related collections aren’t saved with the resource: the `userRoles` or `credentials` in the body of a user are
> ignored without an error. Create each of them by its own request, as in the example below. The localizations are the
> exception, e.g. the `localizedMenuItems` are saved with the menu item.

## The differences from the objects

| | The objects of the classes | The other resources |
|---|---|---|
| Related | The IDs: `"category": 5` | The objects: `"category": { "id": 5 }` |
| Localized values | In the culture of the request: `"name": "Blog"` | A collection: `localizedMenuItems` |
| `fields`, `culture` | Work | `400 Bad Request` |
| An unknown parameter | Ignored if it has no condition | `400 Bad Request` |
| Opened to the visitors | In the admin panel, for each class | In the code, see [Permissions](../access/permissions.md#opening-the-api-to-others) |

## Example: a user of another app

A script creates a user for an app, gives it a role that can only view the content, and gets its API key. It needs the
`Access.Manage` permission:

```http
# The role
POST /api/v1/roles
{ "name": "Website builds", "code": "WebsiteBuilds", "position": 10 }

# Its permission: the ID is got by /api/v1/permissions?code.equals=Content.View
POST /api/v1/role-permissions
{ "role": { "id": 2 }, "permission": { "id": 201 } }

# The user
POST /api/v1/users
{ "name": "Website build", "created": "2026-12-22T10:00:00Z" }

# Its role
POST /api/v1/user-roles
{ "user": { "id": 2 }, "role": { "id": 2 } }

# Its API key
POST /api/v1/credentials
{ "user": { "id": 2 }, "credentialType": { "id": "apiKey" } }
```

The key is in the `secret` of the last response, and it’s returned only this time. For a person, it’s an email and a
password instead:

```json
{
  "user": { "id": 2 },
  "credentialType": { "id": "emailAndPassword" },
  "identifier": "neil@example.com",
  "secret": "..."
}
```

## See also

- [Entities](../extending/entities.md), a resource of your own
- [Permissions](../access/permissions.md), who can call them
- [Endpoints](https://docs.magicalizer.net/guide/http-api/endpoints.html) of Magicalizer
