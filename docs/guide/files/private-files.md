# Private files

A private file is delivered only by its URL with a token, so it’s closed for the visitors and the search engines: the
CVs sent by a form, the invoices, the documents for the partners.

```
https://www.example.com/files/k3f9x2qa/cv.pdf?token=1797932400.dhYd...
```

A file without a token, with a wrong one, or with an expired one is 404, as if it didn’t exist.

## Making a file private

- Check **Private** in the panel of a file in the file manager.
- Make a folder private: its files become private, and the new files uploaded into it are private too. The files can
  then be made public one by one, if needed.
- The temporary files (uploaded for the objects that aren’t saved yet) are always private.

![A private folder in the file manager](../../images/screenshots/admin-files-private.png)

## Who gets the tokens

The API adds the tokens to the URLs of the private files only for the users who can view the files (the `Files.View`
permission), in the file manager and in the objects alike. The others get only the ID of the file
(`"cover": { "id": "aygr7w66" }`), without its name and URL.

So the delivery itself doesn’t need to know the users: a token is the expiration time and the signature of it with the
ID of the file, valid only for that file. It’s signed with the server key (`AccessTokenGenerator:ServerKey`), so the
separate delivery application (see [Delivery and images](delivery-and-images.md)) checks it without the database of the
users.

## The lifetime of the tokens

The tokens are issued with each response of the API, so their lifetime only limits how long a link works if it’s
copied or leaked. It’s an hour by default (and a year at most):

```json
"FileStorage": {
  "TokenLifetime": "01:00:00"
}
```

The expiration time is rounded up to five minutes, so the URLs of a file issued in that time are the same, and the
browser caches the file by its URL.

## Delivery

A private file is delivered so that it doesn’t leak by the way:

- `Cache-Control: private, no-cache`: the proxies and the CDNs don’t keep it;
- `Referrer-Policy: no-referrer`: the URL with the token isn’t sent to the sites its links lead to (e.g. from a PDF);
- `X-Robots-Tag: noindex`: it isn’t indexed if its URL is published by mistake.

The responses of the API with the tokens aren’t cached either, as the tokens expire.

## See also

- [Users and roles](../access/users-and-roles.md)
- [Forms](../content/forms.md#files), the files of the visitors
- [Delivery and images](delivery-and-images.md)
