# Managing files

The files and the folders of the [file manager](../files/file-manager.md) are managed at `/api/v1/files`, e.g. by an
import script or a mobile app that uploads photos. It needs the `Files.View` permission to read, and `Files.Manage` to
change.

## Uploading a file

A file is uploaded as `multipart/form-data`:

```console
curl https://www.example.com/api/v1/files -H "Authorization: Bearer pfk_..." \
  -F folder=blog -F "content=@Red Cover.JPG"
```

```http
HTTP/1.1 201 Created

{
  "id": "bb9r1yno",
  "parent": { "id": "3tvk9cs9", "isFolder": true, "name": "blog" },
  "isFolder": false,
  "name": "red-cover.jpg",
  "isPrivate": false,
  "contentType": "image/jpeg",
  "size": 888095,
  "url": "https://www.example.com/files/bb9r1yno/red-cover.jpg"
}
```

| Value | What it is |
|---|---|
| `content` | The file |
| `folder` | The path of the folder (e.g. `products/2026`), created if it’s missing. Without it, the file is at the top level |
| `parent.id` | The ID of an existing folder, instead of the path |
| `isPrivate` | `true` for a [private file](../files/private-files.md) |

The name is normalized, so take it from the response. The `id` is the value of an image or file member:

```http
POST /api/v1/objects/posts
Content-Type: application/json

{ "url": "/blog/first-flight", "title": "First flight", "cover": "bb9r1yno" }
```

## Getting files

```http
GET /api/v1/files?parentid.equals=3tvk9cs9&isfolder.equals=false&sort=name&limit=20
GET /api/v1/files/bb9r1yno?include=localizedfiles
```

The URL of a private file has a temporary token, so get it right before using it.

## Changing and deleting

`PUT` renames or moves a file, makes it private or public, and sets its alternative texts:

```http
PUT /api/v1/files
Content-Type: application/json

{
  "id": "bb9r1yno",
  "parent": { "id": "3tvk9cs9" },
  "name": "cover.jpg",
  "isPrivate": false,
  "localizedFiles": [
    { "culture": { "id": "en" }, "alt": "The rocket on the launch pad" },
    { "culture": { "id": "uk" }, "alt": "Ракета на стартовому майданчику" }
  ]
}
```

`DELETE /api/v1/files/bb9r1yno` deletes a file, or an empty folder. A folder with files is `400 Bad Request`.

The content of a file can’t be replaced: upload a new one, and set it in the objects.

## See also

- [Delivery and images](../files/delivery-and-images.md), the sizes of an image by its URL
- [Creating and changing objects](writing-objects.md)
- [Importing content](../recipes/importing-content.md)
