# Images

The image tag helper renders an image of the content with its resized versions, so the browser loads the one it needs
for the screen:

```cshtml
<img image="@Model.Cover" sizes="(min-width: 992px) 720px, 100vw" class="img-fluid" />
```

```html
<img src="/files/k3f9x2qa/cover.jpg?w=960&s=..."
     srcset="/files/k3f9x2qa/cover.jpg?w=480&s=... 480w, /files/k3f9x2qa/cover.jpg?w=960&s=... 960w, ..."
     sizes="(min-width: 992px) 720px, 100vw" alt="The rocket on the launch pad" loading="lazy" decoding="async"
     class="img-fluid" />
```

The image is the value of an image member: a property of the model (any type with `Id`, `Name`, `ContentType`, and
`Alt`, e.g. your `ImageViewModel`) or `Model["Cover"]`. Nothing is rendered if it isn’t set.

## Sizes

| Attributes | What is rendered |
|---|---|
| `sizes` | The versions of the `ImageWidths` widths (480, 960, 1440, and 1920 by default), the browser chooses one by `sizes` |
| `sizes` and `image-widths="400,800"` | The versions of these widths |
| `width` and `height` | The image cut to this size (e.g. an avatar or a card), and its double size for the high-density screens |
| `width` or `height` | The image resized to it, keeping the proportions |

```cshtml
@* The avatar of a comment, 48 × 48 (and 96 × 96 for the high-density screens) *@
<img image="@comment.Avatar" width="48" height="48" class="rounded-circle" />
```

The resized versions are made by the file delivery once and cached (see [Delivery and
images](../files/delivery-and-images.md)). The URLs are signed (`s`), so any size works, while the visitors can’t
request other sizes and load the server. The images that can’t be resized (SVG and GIF) are rendered as they are.

## The alternative text and loading

The alternative text is the one of the file in the current culture (the editors set it in the file manager), unless the
`alt` is set. The images are loaded lazily, unless the `loading` is set: use `loading="eager"` for the main image of
the page (e.g. the cover of a post), so it isn’t delayed.

## The URL of an image

`Url.Image` returns the URL of an image, e.g. for a background in CSS or the image of the social networks:

```cshtml
<meta property="og:image" content="@Url.Image(Model.Cover, width: 1200, height: 630)" />
<section style="background-image: url('@Url.Image(Model.Background, width: 1920)')">
```

## See also

- [Delivery and images](../files/delivery-and-images.md)
- [Pages and views](pages-and-views.md)
