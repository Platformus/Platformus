# Localization

The content of a site in several languages is in one object: its localizable members have a value in each culture,
while the others (e.g. a price, a date, a URL, an image) are shared.

## Cultures

The cultures of the content are in **Configuration → Cultures**. One of them is the default one.

![The cultures of the content](../../images/screenshots/admin-cultures.png)

The application uses the same cultures for the requests, so the website and the API pick the culture of a request the
ASP.NET Core way (`UseRequestLocalization`): by the query string, the cookie, or the `Accept-Language` header, and by
the first segment of the URL on the website if it’s turned on (e.g. `/uk/about`, see [Multilingual
sites](../website/multilingual-sites.md)).

## Localizable members

A member is localizable if its values differ per culture. The texts and the HTML can be localizable. The URLs and the
choices can’t: a URL is the same page in every culture, and a choice is a fixed value that a view translates if needed.
The images and the files aren’t localizable either, but each file has the alternative text in each culture.

![A localizable member](../../images/screenshots/admin-member-localizable.png)

In the form of an object, the localizable fields have a value in each culture: switch the culture to translate them.

![The form of an object in another culture](../../images/screenshots/admin-object-culture.png)

## In the API

The API returns the values in the culture of the `culture` parameter, or in the current culture of the request if it
isn’t set:

```http
GET /api/v1/objects/posts/42?culture=uk
```

```json
{ "id": 42, "classCode": "Post", "title": "Перший політ", "price": 100 }
```

`culture=*` returns all the cultures, for the localizable members only (e.g. to edit them or to export the content):

```json
{ "id": 42, "classCode": "Post", "title": { "en": "First flight", "uk": "Перший політ" }, "price": 100 }
```

The localizable values are saved the same way: a value in the culture of the request, or, with `culture=*`, an object
with the values of the cultures.

> [!NOTE]
> A required localizable member is required in all the cultures. With English and Ukrainian, an object with the English
> title only is `400 Bad Request`, so create such objects with `culture=*` and all the values.

## In the views

The website gets the values in the culture of the request, so a view shows `Model.Title` as it is, and the same view
serves all the cultures.

## See also

- [Multilingual sites](../website/multilingual-sites.md)
- [Getting objects](../http-api/getting-objects.md#cultures)
