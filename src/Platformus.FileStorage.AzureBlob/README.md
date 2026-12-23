# Platformus.FileStorage.AzureBlob

Keeps the Platformus files in a container of Azure Blob Storage, set by the "FileStorage" configuration section,
instead of the file system.

```csharp
builder.Services.AddPlatformusAzureBlobFileStorage();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
