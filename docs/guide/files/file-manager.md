# File manager

The files of the content (the images, the documents, the videos) are kept in the file manager: **Files** in the admin
panel. The image and file members choose the files from it or upload new ones, and the editors manage them in one
place.

![The file manager](../../images/screenshots/admin-files.png)

## Folders and files

- **Folders** group the files (e.g. `products`, `blog`). The members of the classes upload into their folders (see the
  **Folder** and **Subfolder** parameters in [Member types](../content/member-types.md)), and the forms of your own
  entities into theirs, so the files of each part of the site stay apart.
- **Uploading** adds the files to the current folder. A file can be up to 100 MB by default (see
  [Storage](storage.md#upload-limits)).
- **Renaming** and **moving** change only the name and the folder: the file keeps its ID and its content.
- **Alternative texts** of an image are set for each culture, and the views and the API use them (see
  [Images](../website/images.md)).
- **Deleting** deletes the file with its resized images. A folder is deleted only when it’s empty.

![The panel of a file with its alternative texts](../../images/screenshots/admin-file-edit.png)

## Names and URLs

A file gets a random ID (e.g. `k3f9x2qa`), and its URL is the ID and the name:

```
https://www.example.com/files/k3f9x2qa/red-sneakers.jpg
```

The names are normalized when the files are uploaded or renamed, so they are the same in the storage and in the URLs
on any system: lowercase, with hyphens instead of the spaces, without the characters that are special in the URLs. The
letters of any language are kept (e.g. `Фото товару.JPG` becomes `фото-товару.jpg`).

A file has only one URL: after renaming, the old URL is 404. Its content never changes, so the browsers and the CDNs
cache it for a year (see [Delivery and images](delivery-and-images.md)).

## Temporary files

A file uploaded in the form of an object that isn’t saved yet is kept in the hidden folder of the temporary files, and
it’s moved to the folder of the member when the object is saved. The temporary files of the objects that weren’t saved
are deleted after a day, and so is the content in the storage that has no file (e.g. left by a failed upload). The
cleanup runs soon after the start of the application and then every hour.

```json
"FileStorage": {
  "TemporaryFileLifetime": "1.00:00:00"
}
```

## Permissions

| Permission | What it allows |
|---|---|
| `Files.View` | To see the file manager, and to get the URLs of the private files (see [Private files](private-files.md)) |
| `Files.Manage` | To upload, rename, move, and delete the files and the folders |

## By the API

The file manager works by `/api/v1/files`, so the files are uploaded and managed by other apps too (e.g. an import
script with an API key):

```console
curl https://www.example.com/api/v1/files -H "Authorization: Bearer pfk_..." \
  -F folder=products -F content=@red-sneakers.jpg
```

See [Managing files](../http-api/files.md) of the API.

## See also

- [Delivery and images](delivery-and-images.md)
- [Private files](private-files.md)
- [Managing files](../http-api/files.md) of the API
