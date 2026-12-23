// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Types of the images that can be resized and cropped by the file delivery (see the "w", "h", "fit", and "crop"
/// parameters of the URL of a file): JPEG, PNG, WebP, BMP, and TIFF. The other files (e.g. the SVG and GIF images, as
/// the GIF ones are usually animated) are delivered as they are, so the clients don't add the parameters to their URLs.
/// </summary>
public static class ImageTypes
{
  private static readonly string[] ResizableContentTypes = ["image/jpeg", "image/png", "image/webp", "image/bmp", "image/tiff"];
  private static readonly string[] ResizableExtensions = [".jpg", ".jpeg", ".png", ".webp", ".bmp", ".tif", ".tiff"];

  /// <summary>
  /// Checks whether the image of the MIME type can be resized.
  /// </summary>
  /// <param name="contentType">MIME type of the file (e.g. "image/jpeg").</param>
  /// <returns><c>true</c> if it can be resized.</returns>
  public static bool IsResizable(string? contentType)
  {
    return contentType != null && ResizableContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase);
  }

  /// <summary>
  /// Checks whether the image can be resized by the extension of its name or URL (if its MIME type isn't known).
  /// </summary>
  /// <param name="filename">Name or URL of the file (the query is ignored).</param>
  /// <returns><c>true</c> if it can be resized.</returns>
  public static bool IsResizableByName(string filename)
  {
    return ResizableExtensions.Contains(Path.GetExtension(filename.Split('?', 2)[0]), StringComparer.OrdinalIgnoreCase);
  }
}
