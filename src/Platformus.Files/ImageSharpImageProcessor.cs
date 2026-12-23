// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Platformus.Files;

/// <summary>
/// Crops and resizes the images by ImageSharp, keeping their format (the delivery processes only the types of
/// <see cref="Core.Shared.ImageTypes"/>). The images larger than <see cref="ImageOptions.MaxPixels"/> (with all their
/// frames) aren't processed, the JPEG and WebP ones are saved with <see cref="ImageOptions.Quality"/>, and the metadata
/// (EXIF, IPTC, XMP) is removed.
/// </summary>
public class ImageSharpImageProcessor : IImageProcessor
{
  private readonly ImageOptions options;

  /// <summary>
  /// Initializes a new instance of the <see cref="ImageSharpImageProcessor"/> class.
  /// </summary>
  /// <param name="options">Image options.</param>
  public ImageSharpImageProcessor(IOptions<ImageOptions> options)
  {
    this.options = options.Value;
  }

  /// <inheritdoc/>
  public async Task<MemoryStream?> ProcessAsync(Stream input, ImageRequest request, CancellationToken cancellationToken = default)
  {
    Image image;

    try
    {
      // The size is checked before loading, as a small file can be a huge image (and it takes a lot of memory). All the
      // frames are loaded (e.g. of an animated WebP image), so they are counted too.
      ImageInfo info = await Image.IdentifyAsync(input, cancellationToken);

      if ((long)info.Width * info.Height * Math.Max(1, info.FrameCount) > this.options.MaxPixels)
        return null;

      input.Position = 0;
      image = await Image.LoadAsync(input, cancellationToken);
    }

    catch (ImageFormatException)
    {
      return null;
    }

    using (image)
    {
      IImageFormat format = image.Metadata.DecodedImageFormat!;

      // The photos are often rotated by the EXIF orientation, so the crop area is set for the image as it's shown.
      image.Mutate(i => i.AutoOrient());

      if (request.Crop is System.Drawing.Rectangle crop)
      {
        Rectangle area = Rectangle.Intersect(new Rectangle(crop.X, crop.Y, crop.Width, crop.Height), new Rectangle(0, 0, image.Width, image.Height));

        if (area.Width <= 0 || area.Height <= 0)
          throw new ArgumentException("The crop area is outside the image.");

        image.Mutate(i => i.Crop(area));
      }

      if (GetSize(image.Width, image.Height, request) is Size size)
        image.Mutate(i => i.Resize(new ResizeOptions { Size = size, Mode = request.Fit == ImageFit.Cover ? ResizeMode.Crop : ResizeMode.Stretch }));

      // The metadata (e.g. the camera and the location of a photo) isn't needed and makes the small images much larger.
      image.Metadata.ExifProfile = null;
      image.Metadata.IptcProfile = null;
      image.Metadata.XmpProfile = null;

      MemoryStream output = new MemoryStream();

      if (format is JpegFormat)
        await image.SaveAsync(output, new JpegEncoder { Quality = this.options.Quality }, cancellationToken);

      else if (format is WebpFormat)
        await image.SaveAsync(output, new WebpEncoder { Quality = this.options.Quality }, cancellationToken);

      else await image.SaveAsync(output, format, cancellationToken);

      output.Position = 0;
      return output;
    }
  }

  // Returns the size of the resized image, or null if it shouldn't be resized (there is no size, or it would be enlarged).
  private static Size? GetSize(int width, int height, ImageRequest request)
  {
    if (request.Width == null && request.Height == null)
      return null;

    // Cover: the image is resized to fill the size and the edges are cut off (by ResizeMode.Crop).
    // If it's smaller than the size, the size is reduced proportionally instead of enlarging the image.
    if (request.Width is int coverWidth && request.Height is int coverHeight && request.Fit == ImageFit.Cover)
    {
      double coverScale = Math.Max((double)coverWidth / width, (double)coverHeight / height);

      return coverScale <= 1
        ? new Size(coverWidth, coverHeight)
        : new Size(Math.Max(1, (int)Math.Round(coverWidth / coverScale)), Math.Max(1, (int)Math.Round(coverHeight / coverScale)));
    }

    // Contain (or only one of the sizes): the image is resized to fit inside the size, keeping the proportions.
    double scale = Math.Min(
      request.Width is int containWidth ? (double)containWidth / width : double.PositiveInfinity,
      request.Height is int containHeight ? (double)containHeight / height : double.PositiveInfinity
    );

    if (scale >= 1)
      return null;

    return new Size(Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
  }
}
