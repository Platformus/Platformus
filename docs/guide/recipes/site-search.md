# Search on the site

A search page of a small or a medium site doesn’t need a search engine: the posts are found by their titles and texts
right in the database. The [filters](../http-api/filtering.md) search in one member, and here a query of Entity
Framework Core searches in several ones at once.

## The controller

[!code-csharp[](../../samples/Recipes/Search/SearchController.cs)]

The search has two steps. First, the IDs of the objects are found by the values in the database: a value of a
localizable member is in `LocalizedProperty`, by culture, and the others are in `Property`. Then `ObjectService` gets
the found objects as the view models, the same way as in the lists.

Your own routes have priority over the pages of the objects, so `/search` works next to them.

## The view

[!code-cshtml[](../../samples/Recipes/Views/Search/Index.cshtml)]

Razor encodes the query, so it can be shown on the page safely.

> [!NOTE]
> If the URLs of the site start with the culture, add its segment to the route, see
> [Multilingual sites](../website/multilingual-sites.md#your-own-pages).

## Limits of this way

- The text is searched as it’s typed: “landing” doesn’t find “landed”, and the case depends on the collation of the
  database (PostgreSQL is case-sensitive, use `EF.Functions.ILike` there).
- The HTML is searched with its tags, so “strong” finds the bold texts.
- Each search reads all the values, which is fine for thousands of the objects, not for millions.

## A search engine

For the relevance, the typos, and the large sites, keep an index in a search engine (Elasticsearch, Meilisearch,
Algolia), and update it by the [events](../events/events.md):

[!code-csharp[](../../samples/Recipes/Events/PostChangesHandler.cs)]

Instead of logging, get the object by `ObjectService`, and put it to the index if it’s published, or remove it if it’s
deleted or a draft. Fill the index with the existing objects once, by a command as in [Importing
content](importing-content.md).

## See also

- [Lists](../website/lists.md)
- [Services](../extending/services.md#the-objects)
- [Events](../events/events.md)
