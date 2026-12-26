# Storage

The files are kept in the file system by default. For several servers, containers, or a cloud hosting, they are kept
in Amazon S3 (or a compatible service) or Azure Blob Storage instead: the file manager, the delivery, and the resizing
work the same way.

## File system

```json
"FileStorage": {
  "RootPath": "files",
  "BaseUrl": "https://www.example.com/files"
}
```

`RootPath` is the directory of the files, relative to the current directory or absolute (e.g. a mounted volume of a
container). The files are stored by the date of the upload, the ID, and the name (e.g.
`2026/12/15/k3f9x2qa-red-sneakers.jpg`), and the resized images in `.cache`. The paths never change, so the directory
is backed up or synchronized as it is.

## Amazon S3

```console
dotnet add package Platformus.FileStorage.S3 --prerelease
```

```csharp
builder.Services.AddPlatformusS3FileStorage();
```

```json
"FileStorage": {
  "RootPath": "my-bucket/platformus",
  "Origin": "https://s3.eu-central-1.amazonaws.com",
  "Identifier": "AKIA...",
  "Secret": "...",
  "BaseUrl": "https://www.example.com/files"
}
```

- `RootPath` starts with the name of the bucket, and the rest is the prefix of the keys (so a bucket can be shared).
- `Origin` is the endpoint of the region of the bucket. Without it, the region of the environment is used (e.g. the
  `AWS_REGION` variable).
- `Identifier` and `Secret` are the access key. Without the secret, the credentials of the environment are used (e.g.
  an IAM role).

The compatible services work the same way with their endpoints, e.g. MinIO for the development
(`"Origin": "http://localhost:9000"`), Cloudflare R2, or DigitalOcean Spaces.

## Azure Blob Storage

```console
dotnet add package Platformus.FileStorage.AzureBlob --prerelease
```

```csharp
builder.Services.AddPlatformusAzureBlobFileStorage();
```

```json
"FileStorage": {
  "RootPath": "files/platformus",
  "Identifier": "mystorageaccount",
  "Secret": "...",
  "BaseUrl": "https://www.example.com/files"
}
```

- `RootPath` starts with the name of the container, and the rest is the prefix of the blobs.
- `Identifier` is the name of the account, `Secret` is its key. Without the secret, the credentials of the environment
  are used (e.g. a managed identity).
- `Origin` is `https://{account}.blob.core.windows.net` by default, set it for Azurite in the development
  (`"Origin": "http://127.0.0.1:10000/devstoreaccount1"`).

> [!TIP]
> Keep `Secret` out of the source code (e.g. in the user secrets, the environment variables, or a key vault).

## The files are still delivered by Platformus

With a remote storage, the files are still delivered by `MapPlatformusFiles` (at `FileStorage:BaseUrl`), not right from
the bucket: the delivery checks the tokens of the private files and the signatures of the resized images, and makes the
resized ones. Put a CDN in front of it to serve the public files from the edge: they are cached for a year and never
change by their URLs.

## Upload limits

`FileStorage:MaxFileSize` is the largest file that can be uploaded (100 MB by default). The web server can have its own
limit (e.g. `maxAllowedContentLength` of IIS, or the limit of a reverse proxy), it must be at least the same. The admin
panel has the same setting (`Files:MaxFileSize` of its configuration), so it doesn’t upload the files the API would
reject.

`FileStorage:FileExtensions` are the types of the files that can be uploaded, any by default:

```json
"FileStorage": {
  "FileExtensions": [ "jpg", "jpeg", "png", "webp", "svg", "pdf" ]
}
```

They are for all the uploads (the file manager, the API, and the forms), so the extensions of a
[file member](../content/member-types.md) or of a [form](../content/forms.md) can only narrow them. A file can’t be
renamed to another extension that isn’t allowed either.

## See also

- [Deployment](../configuration/deployment.md)
- [Settings reference](../configuration/settings.md)
