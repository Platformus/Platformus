// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared;

namespace Platformus.Website.Images;

// Image of the site: the value of an image member in the values of an object (with the ID, the URL, the content type,
// and the alternative text), an object with the "Id" and "Url" (or "Name") properties, and the optional "ContentType"
// and "Alt" ones (e.g. the one of an object as a type, see ObjectService, or a file of the file manager). A URL alone
// isn't an image, as the ID of the file is needed to sign its processing.
internal sealed class Image
{
  public required string Id { get; init; }

  public required string Url { get; init; }

  public string? ContentType { get; init; }

  public string? Alt { get; init; }

  // Whether the image can be resized (see ImageTypes), by its URL if its type isn't known.
  public bool IsResizable => this.ContentType == null ? ImageTypes.IsResizableByName(this.Url) : ImageTypes.IsResizable(this.ContentType);

  // Returns the URL of the image, resized if the size is set (see the file delivery, e.g.
  // "https://example.com/files/k3f9x2qa/photo.jpg?w=300&h=200&s=..."). The resizing is signed, so any size can be used
  // (not only the preset ones of the delivery), as long as the site has the server key.
  public string GetUrl(ImageUrlSigner imageUrlSigner, int? width = null, int? height = null)
  {
    if (!this.IsResizable || (width == null && height == null))
      return this.Url;

    List<string> parameters = [];

    if (width != null)
      parameters.Add($"w={width.Value.ToString(CultureInfo.InvariantCulture)}");

    if (height != null)
      parameters.Add($"h={height.Value.ToString(CultureInfo.InvariantCulture)}");

    // Without the server key the URL isn't signed, so only the preset sizes are delivered.
    if (imageUrlSigner.Sign(this.Id, width, height) is string signature)
      parameters.Add($"s={signature}");

    return $"{this.Url}{(this.Url.Contains('?') ? '&' : '?')}{string.Join('&', parameters)}";
  }

  // Returns the image, or null if the value is empty (e.g. the image isn't set) or isn't an image of the files.
  public static Image? From(object? value, FileUrlBuilder fileUrlBuilder)
  {
    return value switch {
      IReadOnlyDictionary<string, object?> @object when @object.GetValueOrDefault("id") is string { Length: > 0 } id && @object.GetValueOrDefault("url") is string { Length: > 0 } url =>
        new Image { Id = id, Url = url, ContentType = @object.GetValueOrDefault("contentType") as string, Alt = @object.GetValueOrDefault("alt") as string },
      not null and not string when GetProperty(value, "Id") is string { Length: > 0 } id && GetUrl(value, id, fileUrlBuilder) is string url =>
        new Image { Id = id, Url = url, ContentType = GetProperty(value, "ContentType") as string, Alt = GetProperty(value, "Alt") as string },
      _ => null
    };
  }

  // The URL of the file (with the token if it's private), or the one built by its name.
  private static string? GetUrl(object value, string id, FileUrlBuilder fileUrlBuilder)
  {
    if (GetProperty(value, "Url") is string { Length: > 0 } url)
      return url;

    return GetProperty(value, "Name") is string { Length: > 0 } name ? fileUrlBuilder.GetUrl(id, name) : null;
  }

  private static object? GetProperty(object value, string name)
  {
    return value.GetType().GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase)?.GetValue(value);
  }
}
