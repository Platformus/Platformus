# Platformus.Files

Delivers the Platformus files: the public and private files by their URLs, and the images resized and cropped on the
fly (by [ImageSharp](https://sixlabors.com/products/imagesharp/)).

```csharp
builder.Services.AddPlatformusFiles();

// ...

app.MapPlatformusFiles();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
