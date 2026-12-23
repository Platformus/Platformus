# Platformus.FileStorage.S3

Keeps the Platformus files in a bucket of Amazon S3 or a compatible service, set by the "FileStorage" configuration
section, instead of the file system.

```csharp
builder.Services.AddPlatformusS3FileStorage();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
