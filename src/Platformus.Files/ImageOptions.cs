// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Files;

/// <summary>
/// Parameters of the image processing (resizing and cropping), the "Images" configuration section.
/// </summary>
public class ImageOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Images";

  /// <summary>
  /// Preset sizes if <see cref="Sizes"/> are empty: the default widths of the images of the site.
  /// </summary>
  public static readonly IReadOnlyList<string> DefaultSizes = ["w480", "w960", "w1440", "w1920"];

  // The sizes of the images of the admin panel, they are always allowed, so a list of the app doesn't break it. They
  // are twice as large as the images on the screen (for the high-density screens): the thumbnails of the file manager
  // list (2rem), the ones of the file selector (4rem), and the cards of the file manager and the previews of the image
  // fields (16rem at most, the whole image is shown).
  private static readonly string[] AdminSizes = ["w64-h64", "w128-h128", "w512-h512-contain"];

  private HashSet<ImageRequest>? presets;

  /// <summary>
  /// Maximum width and height that can be requested, in pixels (by a signed URL too, see <see cref="Sizes"/>).
  /// </summary>
  public int MaxSize { get; set; } = 4000;

  /// <summary>
  /// Maximum number of pixels of the original image that can be processed (it's loaded into the memory), with all its
  /// frames if it's animated. The larger images are delivered as they are.
  /// </summary>
  public long MaxPixels { get; set; } = 25_000_000;

  /// <summary>
  /// Quality of the JPEG and WebP images (1-100).
  /// </summary>
  public int Quality { get; set; } = 80;

  /// <summary>
  /// Preset sizes that can be requested without the signature (by the URLs the clients build, e.g. a frontend app):
  /// "w480" (the width, the height keeps the proportions), "h600" (the height), "w480-h360" (both, the image covers
  /// them and the edges are cut off), or "w400-h400-contain" (both, the image fits inside them). Any other size (or a
  /// crop) needs the signature of the server (see <c>ImageUrlSigner</c>, e.g. the images of the site have it), so
  /// nobody can fill the cache and load the CPU with the endless combinations. If it's empty,
  /// <see cref="DefaultSizes"/> are used (the list is empty by default, as the configuration adds its values to the
  /// ones of the list instead of replacing them). The sizes of the admin panel are always allowed.
  /// </summary>
  public List<string> Sizes { get; set; } = [];

  /// <summary>
  /// Checks <see cref="Sizes"/>: each one is valid and not larger than <see cref="MaxSize"/>.
  /// </summary>
  /// <returns><c>true</c> if the sizes can be used.</returns>
  public bool AreSizesValid()
  {
    return this.Sizes.All(s => ImageRequest.TryParsePreset(s, out ImageRequest? request) && (request!.Width ?? 0) <= this.MaxSize && (request.Height ?? 0) <= this.MaxSize);
  }

  // Checks whether the processing is one of the preset sizes (without a crop).
  internal bool IsPreset(ImageRequest request)
  {
    // The sizes are parsed once (they are validated on start), the options don't change.
    this.presets ??= (this.Sizes.Count == 0 ? DefaultSizes : this.Sizes).Concat(AdminSizes).Select(s => ImageRequest.TryParsePreset(s, out ImageRequest? preset) ? preset : null).OfType<ImageRequest>().ToHashSet();
    return this.presets.Contains(request);
  }
}
