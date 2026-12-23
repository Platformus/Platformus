// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Drawing;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Platformus.Files;

/// <summary>
/// Processing of an image requested by the query parameters, e.g.
/// "?w=300&amp;h=200&amp;fit=contain&amp;crop=10,10,800,600":
/// <list type="bullet">
///   <item>
///     <c>w</c>, <c>h</c> — the width and the height in pixels. If only one is set, the other one keeps the proportions.
///   </item>
///   <item><c>fit</c> — "cover" (by default) or "contain", if both of the sizes are set.</item>
///   <item>
///     <c>crop</c> — the area of the original image ("x,y,width,height" in pixels) that is cut out before resizing.
///   </item>
/// </list>
/// The images are never enlarged. Without the signature ("s", see <c>ImageUrlSigner</c>) only the preset sizes can be
/// requested (see <see cref="ImageOptions.Sizes"/>).
/// </summary>
/// <param name="Width">Width in pixels, or <c>null</c> to keep the proportions.</param>
/// <param name="Height">Height in pixels, or <c>null</c> to keep the proportions.</param>
/// <param name="Fit">How the image fits the width and height, if both of them are set.</param>
/// <param name="Crop">Area of the original image that is cut out before resizing, or <c>null</c>.</param>
public record ImageRequest(int? Width, int? Height, ImageFit Fit, Rectangle? Crop)
{
  // Returns the filename of the processed image in the cache by the extension of the original one, e.g.
  // "w300-h200-cover.jpg" for ".jpg". The values are parsed (so normalized), so the same image always has the same name.
  internal string GetCachedFilename(string extension)
  {
    StringBuilder filename = new StringBuilder();

    if (this.Crop is Rectangle crop)
      filename.Append(CultureInfo.InvariantCulture, $"c{crop.X}.{crop.Y}.{crop.Width}.{crop.Height}-");

    if (this.Width != null)
      filename.Append(CultureInfo.InvariantCulture, $"w{this.Width}-");

    if (this.Height != null)
      filename.Append(CultureInfo.InvariantCulture, $"h{this.Height}-");

    if (this.Width != null && this.Height != null)
      filename.Append(this.Fit == ImageFit.Cover ? "cover-" : "contain-");

    return filename.ToString().TrimEnd('-') + extension.ToLowerInvariant();
  }

  // Returns the crop area as it's signed ("x,y,width,height"), or null if there is none.
  internal string? GetCropText()
  {
    return this.Crop is Rectangle crop ? FormattableString.Invariant($"{crop.X},{crop.Y},{crop.Width},{crop.Height}") : null;
  }

  // Parses a preset size (see ImageOptions.Sizes): "w480", "h600", "w480-h360", or "w400-h400-contain". Returns false
  // if it's invalid. The request is normalized the same way as the parsed query, so they are compared.
  internal static bool TryParsePreset(string? value, out ImageRequest? request)
  {
    request = null;

    if (string.IsNullOrEmpty(value))
      return false;

    int? width = null;
    int? height = null;
    ImageFit? fit = null;

    foreach (string part in value.Split('-'))
    {
      if (part.Length > 1 && part[0] == 'w' && width == null && height == null && fit == null && TryParseNumber(part[1..], out int w) && w > 0)
        width = w;

      else if (part.Length > 1 && part[0] == 'h' && height == null && fit == null && TryParseNumber(part[1..], out int h) && h > 0)
        height = h;

      else if (part is "cover" or "contain" && width != null && height != null && fit == null)
        fit = part == "cover" ? ImageFit.Cover : ImageFit.Contain;

      else return false;
    }

    if (width == null && height == null)
      return false;

    request = new ImageRequest(width, height, width != null && height != null ? fit ?? ImageFit.Cover : ImageFit.Contain, null);
    return true;
  }

  // Parses the query parameters, the width and the height can't be larger than maxSize. Returns false if the parameters
  // are invalid, the request is null if there are no parameters (the original image is requested).
  internal static bool TryParse(IQueryCollection query, int maxSize, out ImageRequest? request)
  {
    request = null;

    if (!TryParseSize(query["w"], maxSize, out int? width) || !TryParseSize(query["h"], maxSize, out int? height) ||
      !TryParseFit(query["fit"], out ImageFit fit) || !TryParseCrop(query["crop"], out Rectangle? crop))
      return false;

    // The fit makes sense only if both of the sizes are set, so it's the same otherwise (and the same image is cached).
    if (width != null || height != null || crop != null)
      request = new ImageRequest(width, height, width != null && height != null ? fit : ImageFit.Contain, crop);

    return true;
  }

  private static bool TryParseSize(StringValues values, int maxSize, out int? size)
  {
    size = null;

    if (!TryGetValue(values, out string? value))
      return false;

    if (value == null)
      return true;

    if (!TryParseNumber(value, out int number) || number < 1 || number > maxSize)
      return false;

    size = number;
    return true;
  }

  private static bool TryParseFit(StringValues values, out ImageFit fit)
  {
    fit = ImageFit.Cover;

    if (!TryGetValue(values, out string? value))
      return false;

    if (value == null || value.Equals("cover", StringComparison.OrdinalIgnoreCase))
      return true;

    if (value.Equals("contain", StringComparison.OrdinalIgnoreCase))
    {
      fit = ImageFit.Contain;
      return true;
    }

    return false;
  }

  private static bool TryParseCrop(StringValues values, out Rectangle? crop)
  {
    crop = null;

    if (!TryGetValue(values, out string? value))
      return false;

    if (value == null)
      return true;

    string[] parts = value.Split(',');

    if (parts.Length != 4 || !TryParseNumber(parts[0], out int x) || !TryParseNumber(parts[1], out int y) ||
      !TryParseNumber(parts[2], out int width) || !TryParseNumber(parts[3], out int height) || width < 1 || height < 1)
      return false;

    crop = new Rectangle(x, y, width, height);
    return true;
  }

  // Gets the only value of the parameter (null if there is no parameter), a repeated parameter is invalid.
  private static bool TryGetValue(StringValues values, out string? value)
  {
    value = values.Count == 1 && !string.IsNullOrEmpty(values[0]) ? values[0] : null;
    return values.Count <= 1;
  }

  // Only the digits are allowed (no signs, spaces etc.).
  private static bool TryParseNumber(string value, out int number)
  {
    return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);
  }
}
