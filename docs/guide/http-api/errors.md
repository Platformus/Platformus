# Errors

The API answers with the standard HTTP statuses, and describes the errors as the problem details of
[RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) (`application/problem+json`).

## The statuses

| Status | When | The body |
|---|---|---|
| `400 Bad Request` | A value, a filter, a sorting, or an inclusion is invalid | The errors by the names |
| `401 Unauthorized` | The request needs a user, and has no token, or the token is invalid or expired | Empty, `WWW-Authenticate: Bearer` |
| `403 Forbidden` | The user has no permission for it | Empty |
| `404 Not Found` | There is no such object, class, or file, or it’s a draft the user can’t see. Also a `PATCH` with a wrong [content type](writing-objects.md#update) | Empty, or the problem details without `errors` |
| `405 Method Not Allowed` | The resource doesn’t have this method | Empty |
| `500 Internal Server Error` | An exception in the application, it’s in its log | |

An anonymous request for the objects of an unknown class is `401`, not `404`, so the visitors can’t find out what
classes there are.

## Validation errors

The `errors` are grouped by the names, and a name can have several messages:

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json; charset=utf-8

{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "title": ["Title: The value is required."],
    "url": ["Url: The URL is already used by another object."]
  }
}
```

| Request | The names of the errors |
|---|---|
| The objects of the classes | The codes of the members in camel case (`title`) |
| Your own entities, and the resources of Platformus | The properties of the DTOs (`Name`, `Date`) |
| A form submission | The codes of the fields (`Email`) |
| A query | The parameters (`title.contain`, `include`) |
| Nothing in particular (e.g. a wrong password) | An empty name (`""`) |

The names are compared with the fields of your form ignoring case:

```js
function getErrors(problem, field) {
  const name = Object.keys(problem.errors ?? {}).find(n => n.toLowerCase() === field.toLowerCase());

  return name ? problem.errors[name] : [];
}
```

## Common messages

| Message | What to check |
|---|---|
| There is no member 'titel'. | The code of the member, in a filter or in the body |
| The filter 'title.contain' is invalid. | The [condition](filtering.md#conditions) and the value: the type of the member may not have it |
| The objects can't be sorted by 'tags'. | A member with several values, a file, or HTML can’t be sorted by |
| The query parameter isn't supported. | The name of a filter of a resource that isn’t a class (e.g. `/api/v1/roles?foo=1`). The objects of the classes ignore the unknown parameters without a condition |
| There is no relation 'nope'. | `include` takes only the relation members of the class |
| Some of the related objects no longer exist or belong to another class. | The IDs in a relation, and its **Class** parameter |
| The 'created' can't be changed. | `PATCH` changes the members and `isPublished` only |
| The ID is required. | `PUT` needs the `id` in the body |
| The class can have one object only, and it already exists. | It’s a singleton: change its object instead |
| The email or password is invalid. | The credentials, see [Authentication](authentication.md) |

`403` with “The related objects can't be included.” means that the user can’t get the objects of an included class: open
its GET method too.

## Your own errors

A service of your own reports an error by throwing a `ValidationException` of FluentValidation, and the API turns it
into the same response, see [Services](../extending/services.md#errors).

## See also

- [Common problems](../troubleshooting/common-problems.md), the errors of the application
- [Authentication](authentication.md)
- [Errors](https://docs.magicalizer.net/guide/http-api/errors.html) of Magicalizer
