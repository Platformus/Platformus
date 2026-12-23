# Delivery and images

The files are delivered by their URLs, and the images are resized and cropped on the fly by the query parameters, so
the site or the app requests the size it needs from the original image the editor uploaded.

```csharp
builder.Services.AddPlatformusFiles();

// ...

app.MapPlatformusFiles();
```

The files are delivered at the path of `FileStorage:BaseUrl`:

```json
"FileStorage": {
  "BaseUrl": "https://www.example.com/files"
}
```

The URL is absolute, as the API returns the absolute URLs of the files (the frontends can be on other domains).

## Caching

A public file is delivered with `Cache-Control: public, max-age=31536000, immutable`: its URL is always the same
content, so the browsers and the CDNs keep it for a year. The ETag is the ID of the file, and the ranges are supported
(e.g. for the videos).

The files are delivered from the domain of the site, so a file can’t run scripts there even if it’s opened directly:
each one has `X-Content-Type-Options: nosniff` and a sandboxing `Content-Security-Policy` (except the PDFs, as the
viewers of the browsers don’t show them with it). The type of a file is the one of the extension it was uploaded with,
so a renamed file is still delivered as what it is.

## Resizing images

| Parameter | What it does | Example |
|---|---|---|
| `w`, `h` | The width and the height in pixels. If only one is set, the other one keeps the proportions | `?w=960` |
| `fit` | If both are set: `cover` (by default) fills the size and cuts off the edges, `contain` fits the image inside it | `?w=400&h=400&fit=contain` |
| `crop` | The area of the original image (`x,y,width,height`) cut out before resizing | `?crop=0,0,800,600&w=400` |

```
https://www.example.com/files/k3f9x2qa/red-sneakers.jpg?w=480&h=360
```

JPEG, PNG, WebP, BMP, and TIFF images are resized. They are never enlarged, they keep their format, and their metadata
(EXIF, IPTC, XMP) is removed. The other files (e.g. SVG, GIF, or PDF) are delivered as they are, whatever the
parameters. A resized image is made once and kept in the storage (in `.cache`, next to the original), so the next
requests read it.

## Presets and signatures

Anyone could request the endless sizes, fill the storage with them, and load the CPU. So without a signature only the
preset sizes can be requested, the ones a frontend builds itself:

```json
"Images": {
  "Sizes": [ "w480", "w960", "w1440", "w1920", "w400-h400", "w200-h200-contain" ]
}
```

| Preset | What it is |
|---|---|
| `w480` | The width, the height keeps the proportions |
| `h600` | The height, the width keeps the proportions |
| `w480-h360` | Both, the image covers them (`fit=cover`) |
| `w400-h400-contain` | Both, the image fits inside them (`fit=contain`) |

The widths of 480, 960, 1440, and 1920 pixels are the presets by default, and your list replaces them. The sizes of the
previews in the admin panel are always allowed. Any other size or a crop is `400 Bad Request` without the signature of
the server (the `s` parameter): the image tag helper and `Url.Image` of the website sign their URLs, so the views can
use any size (see [Images](../website/images.md)).

| Setting | Default | What it does |
|---|---|---|
| `Images:Sizes` | `w480`, `w960`, `w1440`, `w1920` | The preset sizes |
| `Images:MaxSize` | 4000 | The largest width or height that can be requested, signed too |
| `Images:MaxPixels` | 25 000 000 | The largest original image that is processed (larger ones are delivered as they are) |
| `Images:Quality` | 80 | The quality of the JPEG and WebP images |

## A separate delivery

The files can be delivered by a separate application (e.g. at `https://files.example.com`), so the resizing doesn’t
load the site and the API. It needs the services of Platformus with the same database, the same server key
(`AccessTokenGenerator:ServerKey`, it checks the tokens and the signatures), and the same `FileStorage` settings:

```csharp
builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddPlatformus(_ => { });
builder.Services.AddPlatformusFiles();

WebApplication app = builder.Build();

app.MapPlatformusFiles();
app.Run();
```

`FileStorage:BaseUrl` of both applications is then `https://files.example.com`, and the files are delivered at the
root of that domain.

## Your own image processor

The images are processed by ImageSharp. Another library (e.g. a faster native one) is used by implementing
`IImageProcessor` and registering it:

```csharp
builder.Services.AddSingleton<IImageProcessor, MyImageProcessor>();
```

## Rate limiting

`MapPlatformusFiles` returns the endpoint builder, so the delivery gets the policies of ASP.NET Core as usual:

```csharp
app.MapPlatformusFiles().RequireRateLimiting("files");
```

## See also

- [Images](../website/images.md) in the views
- [Private files](private-files.md)
- [Storage](storage.md)
