// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Website.Images;

/// <summary>
/// Renders an image of the site with the resized versions (see the file delivery), so the browser loads the one it
/// needs: <c>&lt;img image="@Model["Image"]" sizes="(min-width: 800px) 50vw, 100vw" class="post__image" /&gt;</c>.
/// The image is the value of an image member of the object (in its values or in its model). Without the fixed size
/// the browser chooses one of <see cref="WebsiteOptions.ImageWidths"/> by the "sizes" (or the "image-widths"
/// attribute, e.g. "400,800"), with the "width" and "height" (or one of them) the image is cut to them (e.g. a
/// preview), with the double size for the high-density screens.
/// The alternative text is the one of the file in the current culture unless the "alt" is set, the image is loaded
/// lazily unless the "loading" is set (e.g. "eager" for the main image of the page). The vector and the animated images
/// (SVG, GIF) aren't resized. Nothing is rendered if the image isn't set.
/// </summary>
[HtmlTargetElement("img", Attributes = ImageAttributeName)]
public class ImageTagHelper : TagHelper
{
  private const string ImageAttributeName = "image";
  private const string WidthsAttributeName = "image-widths";

  private readonly WebsiteOptions options;
  private readonly ImageUrlSigner imageUrlSigner;
  private readonly FileUrlBuilder fileUrlBuilder;

  /// <summary>
  /// Image: the value of an image member of an object.
  /// </summary>
  [HtmlAttributeName(ImageAttributeName)]
  public object? Image { get; set; }

  /// <summary>
  /// Comma-separated widths of the resized images (e.g. "400,800"), instead of
  /// <see cref="WebsiteOptions.ImageWidths"/> (the invalid ones are skipped).
  /// </summary>
  [HtmlAttributeName(WidthsAttributeName)]
  public string? Widths { get; set; }

  /// <summary>
  /// Creates the tag helper.
  /// </summary>
  public ImageTagHelper(IOptions<WebsiteOptions> options, ImageUrlSigner imageUrlSigner, FileUrlBuilder fileUrlBuilder)
  {
    this.options = options.Value;
    this.imageUrlSigner = imageUrlSigner;
    this.fileUrlBuilder = fileUrlBuilder;
  }

  /// <inheritdoc/>
  public override void Process(TagHelperContext context, TagHelperOutput output)
  {
    Image? image = Images.Image.From(this.Image, this.fileUrlBuilder);

    if (image == null)
    {
      output.SuppressOutput();
      return;
    }

    int? width = GetSize(output, "width");
    int? height = GetSize(output, "height");

    if (!image.IsResizable)
      output.Attributes.SetAttribute("src", image.GetUrl(this.imageUrlSigner));

    // The fixed size (e.g. a preview), and the double one for the high-density screens.
    else if (width != null || height != null)
    {
      output.Attributes.SetAttribute("src", image.GetUrl(this.imageUrlSigner, width, height));
      output.Attributes.SetAttribute("srcset", $"{image.GetUrl(this.imageUrlSigner, width * 2, height * 2)} 2x");
    }

    // The browser chooses the width by the "sizes" (the width of the page by default), the middle one is for the ones
    // that can't.
    else
    {
      IReadOnlyList<int> widths = this.GetWidths();

      output.Attributes.SetAttribute("src", image.GetUrl(this.imageUrlSigner, widths[(widths.Count - 1) / 2]));
      output.Attributes.SetAttribute("srcset", string.Join(", ", widths.Select(w => $"{image.GetUrl(this.imageUrlSigner, w)} {w.ToString(CultureInfo.InvariantCulture)}w")));
    }

    if (!output.Attributes.ContainsName("alt"))
      output.Attributes.SetAttribute("alt", image.Alt ?? string.Empty);

    if (!output.Attributes.ContainsName("loading"))
      output.Attributes.SetAttribute("loading", "lazy");

    if (!output.Attributes.ContainsName("decoding"))
      output.Attributes.SetAttribute("decoding", "async");
  }

  // Returns the widths of the "image-widths" attribute (the invalid ones are skipped), or the ones of the options if
  // there are none.
  private IReadOnlyList<int> GetWidths()
  {
    List<int> widths = (this.Widths ?? string.Empty)
      .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Select(w => int.TryParse(w, NumberStyles.None, CultureInfo.InvariantCulture, out int width) ? width : 0)
      .Where(w => w > 0)
      .ToList();

    if (widths.Count != 0)
      return widths;

    return this.options.ImageWidths.Count == 0 ? WebsiteOptions.DefaultImageWidths : this.options.ImageWidths;
  }

  private static int? GetSize(TagHelperOutput output, string name)
  {
    return output.Attributes.TryGetAttribute(name, out TagHelperAttribute? attribute) && int.TryParse(attribute.Value?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int size) ? size : null;
  }
}
