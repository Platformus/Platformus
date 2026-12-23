# Publication and preview

An object is either published or a draft. The drafts are seen only by the ones who manage the content, so an article
can be written, checked, and shown to someone before the visitors see it.

## Drafts

A new object is a draft unless **Published** is checked in its form. The status is changed on the page of the object
(**Publish** and **Unpublish**), or for several objects at once in the list.

![A draft on the page of an object](../../images/screenshots/admin-object-draft.png)

| Who | What they get |
|---|---|
| The users who can manage the objects of the class (e.g. the editors) | The published objects and the drafts |
| The others (e.g. the visitors of the site, the API open to anyone) | The published objects only |

The website shows only the published objects, and the sitemap and the RSS feeds have only them.

## Preview

**Open** on the page of a draft opens it on the website by its URL with a preview token, e.g.:

```
https://www.example.com/blog/first-flight?preview=1798015045.aQfk...
```

The token is valid for one object (even if its URL changes) for a day, so the link can be sent to someone who can’t
log in to the admin panel. It’s signed with the server key (`AccessTokenGenerator:ServerKey`), so changing the key
revokes all the tokens.

![The preview of a draft on the website](../../images/screenshots/website-preview.png)

A frontend on another platform (e.g. Next.js) shows the drafts the same way: it passes the token to the API, and the API
returns the draft:

```http
GET /api/v1/objects?url=/blog/first-flight&preview=1798015045.aQfk...
```

The admin panel builds the link from the `Website` configuration of the admin panel, which must match the website:

```json
"Website": {
  "BaseUrl": "https://www.example.com",
  "UseCultureSegment": true
}
```

`BaseUrl` is empty if the admin panel and the website are the same application, and it’s set for a separate frontend.
`UseCultureSegment` adds the culture to the URLs (e.g. `/uk/blog/first-flight`).

> [!TIP]
> A frontend shouldn’t cache the pages with the preview tokens, and shouldn’t let the search engines index them (e.g.
> `noindex`), as the Headless Blog sample does.

## See also

- [Getting objects](../http-api/getting-objects.md#drafts-and-preview)
- [A headless backend](../getting-started/headless-backend.md)
