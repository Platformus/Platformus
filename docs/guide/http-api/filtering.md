# Filtering objects

A list is filtered by the query parameters of the form `key.condition=value`, where the key is a member code or a
field of the objects, in lowercase:

```http
GET /api/v1/objects/products?price.from=10&price.to=50&title.contains=pizza&ispublished.equals=true
```

All the conditions must match. The keys and the conditions are compared ignoring case. A member that isn’t in the class,
a condition its type doesn’t have, or a value that can’t be read is `400 Bad Request`:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "titel.contains": ["There is no member 'titel'."] }
}
```

A parameter without a condition that the API doesn’t know (e.g. `foo=1`) is ignored.

## Conditions

| Values | Members and fields | Conditions |
|---|---|---|
| Text | the plain texts, HTML, URL, choice | `isnull`, `equals`, `notequals`, `contains`, `startswith`, `endswith`, `in`, `notin` |
| Numbers | integer and decimal numbers | `isnull`, `equals`, `notequals`, `from`, `to`, `in`, `notin` |
| Dates | date, date and time, `created`, `modified` | `isnull`, `equals`, `notequals`, `from`, `to`, `in`, `notin` |
| Yes or no | Boolean flag, `isPublished` | `isnull`, `equals` |
| Related objects | relation (by the IDs of the related objects), `id` | `isnull`, `equals`, `notequals`, `from`, `to`, `in`, `notin` |

| Condition | Matches | Example |
|---|---|---|
| `isnull` | `true`: no value, `false`: any value | `category.isnull=false` |
| `equals`, `notequals` | The values (not) equal to the value | `category.equals=5` |
| `from`, `to` | The values from or to the value, including it | `price.from=10&price.to=20` |
| `in`, `notin` | The values (not) among the values, the parameter is repeated for each one | `id.in=3&id.in=7` |
| `contains`, `startswith`, `endswith` | The texts that contain, start, or end with the value | `title.startswith=How` |

The files and the images can’t be filtered by.

## Values

| Type | Format | Example |
|---|---|---|
| Numbers | Digits with a dot as the decimal separator | `price.from=9.5` |
| Dates | The day | `publicationdate.from=2026-12-01` |
| Dates and times | ISO 8601, UTC if there is no offset | `created.from=2026-12-01T10:00:00Z` |
| Yes or no | `true` or `false` | `isfeatured.equals=true` |

The texts are compared by the database, as in its other queries: its collation decides whether the case is ignored
(e.g. SQL Server ignores it by default, PostgreSQL doesn’t).

## Members with several values

An object with several values (e.g. the tags or a multiple choice) matches if any of them matches:

```http
# The posts with the tag 3 or the tag 7
GET /api/v1/objects/posts?tags.in=3&tags.in=7

# The posts with the tag 3
GET /api/v1/objects/posts?tags.equals=3
```

## Examples

```http
# The published posts of a category, the newest first
GET /api/v1/objects/posts?category.equals=5&ispublished.equals=true&sort=-publicationdate&limit=10

# The products changed since the last synchronization
GET /api/v1/objects/products?modified.from=2026-12-15T10:00:00Z

# The events of December
GET /api/v1/objects/events?date.from=2026-12-01&date.to=2026-12-31&sort=date

# The pages without a description
GET /api/v1/objects/pages?metadescription.isnull=true
```

## See also

- [Getting objects](getting-objects.md)
- [Member types](../content/member-types.md)
- [Search on the site](../recipes/site-search.md), in several members at once
