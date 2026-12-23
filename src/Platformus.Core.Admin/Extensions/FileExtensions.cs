// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Platformus.Core.Shared;
using File = Platformus.Core.Api.Dto.File;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of <see cref="File"/> to show the files.
/// </summary>
public static class FileExtensions
{
  /// <summary>
  /// Whether the file is an image (by its MIME type), so it has a preview and the alternative texts.
  /// </summary>
  public static bool IsImage(this File file) => !file.IsFolder && file.ContentType?.StartsWith("image/", StringComparison.Ordinal) == true;

  /// <summary>
  /// Returns the alternative text of the image in the culture (the current one by default), or <c>null</c> if there is none.
  /// The localizations must be included.
  /// </summary>
  public static string? GetAlt(this File file, string? cultureId = null)
  {
    cultureId ??= CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

    return file.LocalizedFiles?.FirstOrDefault(lf => lf.Culture?.Id == cultureId)?.Alt;
  }

  /// <summary>
  /// Returns the URL of the image resized (and cached) by the server, e.g. of a thumbnail, by the URL the API returns
  /// (see <see cref="File.Url"/>, it has the token of a private file already). The image is never enlarged. The URL of
  /// a file that can't be resized (see <see cref="ImageTypes"/>, e.g. an SVG image) is returned as it is.
  /// </summary>
  /// <param name="file">Image file.</param>
  /// <param name="width">Width in pixels, or <c>null</c> to keep the proportions by the height.</param>
  /// <param name="height">Height in pixels, or <c>null</c> to keep the proportions by the width.</param>
  /// <param name="contain">
  /// Whether the image fits inside both of the sizes, otherwise it fills them and the edges are cut off.
  /// </param>
  /// <returns>
  /// URL (e.g. "https://example.com/files/k3f9x2qa/red-sneakers.jpg?w=300&amp;h=200"), or <c>null</c> if it's a folder.
  /// </returns>
  public static string? GetImageUrl(this File file, int? width, int? height = null, bool contain = false)
  {
    if (file.Url == null || !ImageTypes.IsResizable(file.ContentType))
      return file.Url;

    List<string> parameters = [];

    if (width != null)
      parameters.Add($"w={width}");

    if (height != null)
      parameters.Add($"h={height}");

    if (contain && width != null && height != null)
      parameters.Add("fit=contain");

    if (parameters.Count == 0)
      return file.Url;

    return $"{file.Url}{(file.Url.Contains('?') ? '&' : '?')}{string.Join('&', parameters)}";
  }

  /// <summary>
  /// Returns the extension of the filename without the dot in the lower case (e.g. "pdf"), or an empty string if there
  /// is none.
  /// </summary>
  public static string GetExtension(this File file) => Path.GetExtension(file.Name ?? string.Empty).TrimStart('.').ToLowerInvariant();

  /// <summary>
  /// Returns the Bootstrap Icons class of the file type (e.g. "bi-file-earmark-pdf").
  /// </summary>
  public static string GetIcon(this File file) => file.ContentType switch {
    _ when file.IsFolder => "bi-folder-fill",
    string t when t.StartsWith("image/", StringComparison.Ordinal) => "bi-file-earmark-image",
    string t when t.StartsWith("video/", StringComparison.Ordinal) => "bi-file-earmark-play",
    string t when t.StartsWith("audio/", StringComparison.Ordinal) => "bi-file-earmark-music",
    string t when t.StartsWith("text/", StringComparison.Ordinal) => "bi-file-earmark-text",
    "application/pdf" => "bi-file-earmark-pdf",
    "application/zip" or "application/x-zip-compressed" or "application/x-7z-compressed" or "application/x-rar-compressed" => "bi-file-earmark-zip",
    _ => "bi-file-earmark"
  };

  /// <summary>
  /// Returns the size in the largest units that fit (e.g. "1.5 MB").
  /// </summary>
  public static string GetFormattedSize(this File file)
  {
    string[] units = ["B", "KB", "MB", "GB"];
    double value = file.Size;
    int unit = 0;

    while (value >= 1024 && unit < units.Length - 1)
    {
      value /= 1024;
      unit++;
    }

    return unit == 0 ? $"{file.Size} {units[0]}" : $"{value:0.#} {units[unit]}";
  }
}
