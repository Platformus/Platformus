# Importing content

The content of an old site is moved to Platformus by a small importer: it reads the exported posts, uploads their
images, and creates the objects by the services. The same importer fills a new environment with the content, or
synchronizes it with another system.

The code is in
[docs/samples/Recipes](https://github.com/Platformus/Platformus/tree/HEAD/docs/samples/Recipes).

## 1. Create the classes

Create the classes in the admin panel, [export](../content/data-model-import.md) them, and keep the file in the
repository. Then each environment gets the same classes by one import, before the content.

## 2. Prepare the data

Any source will do: a JSON file, a CSV one, the database of the old site, its API. Here it’s `posts.json`, with the
texts in each culture and the images next to it:

[!code-json[](../../samples/Recipes/posts.json)]

[!code-csharp[](../../samples/Recipes/Import/ImportedPost.cs)]

## 3. Write the importer

[!code-csharp[](../../samples/Recipes/Import/PostImporter.cs)]

- `ClassCache` gives the class with its members.
- The values are JSON, the same as the ones of the [API](../http-api/writing-objects.md): the codes of the members,
  the objects by culture for the localizable ones, and the ID for a file.
- `ObjectService.AllCultures` means that the localizable values are given in all the cultures.
- An existing post is skipped, so the import can be stopped and run again. To update it instead, call `EditAsync` with
  the ID of the found object.

The values are validated and the HTML is sanitized as usual, so an invalid post stops the import with a
`ValidationException` that names the member. A culture of the texts must exist in **Configuration → Cultures**.

## 4. Run it

Register the importer as a scoped service, and run it by an argument instead of starting the site:

```csharp
builder.Services.AddScoped<PostImporter>();
```

[!code-csharp[](../../samples/Recipes/Program.cs#Import)]

```console
dotnet run -- import posts.json
```

> [!TIP]
> Stop the site for a large import, or run it in the application itself (e.g. by an endpoint for the administrators).
> The importer is another process, so the events of its changes clear its own caches, and the running site shows the new
> posts only when its caches expire.

## Many objects

Each object is saved separately, with its events, which is fine for thousands of them. If you need more:

- run it in the background, and log the progress;
- create the related objects first (the categories, then the posts), and keep the dictionary of their new IDs;
- turn the [webhooks](../events/webhooks.md) off for the import, and rebuild the frontend once at the end.

## From another application

A script in another language does the same by the API: `POST /api/v1/files` for the images, then
`POST /api/v1/objects/posts?culture=*` for the posts, with an [API key](../access/api-keys.md).

## See also

- [Services](../extending/services.md)
- [Managing files](../http-api/files.md) and [Creating objects](../http-api/writing-objects.md) of the API
- [Testing](testing.md), with a test of this importer
