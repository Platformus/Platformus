// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// Builds the absolute URLs of the files by their IDs and names (e.g.
/// "https://example.com/files/k3f9x2qa/red-sneakers.jpg"), see <see cref="FileStorageOptions.BaseUrl"/>. A file has
/// only one URL: it's delivered only if the name in the URL is its current one.
/// </summary>
public class FileUrlBuilder
{
  private readonly string baseUrl;

  /// <summary>
  /// Path the files are delivered at (e.g. "/files", or "/" if they are delivered at the root of their domain).
  /// </summary>
  public string BasePath { get; }

  /// <summary>
  /// Creates the builder.
  /// </summary>
  public FileUrlBuilder(IOptions<FileStorageOptions> options)
  {
    Uri uri = new Uri(options.Value.BaseUrl, UriKind.Absolute);

    this.baseUrl = uri.AbsoluteUri.TrimEnd('/');
    this.BasePath = "/" + uri.AbsolutePath.Trim('/');
  }

  /// <summary>
  /// Returns the URL of a file.
  /// </summary>
  /// <param name="id">ID of the file.</param>
  /// <param name="name">Name of the file.</param>
  /// <param name="token">Token of a private file (see <see cref="FileTokenService"/>), or <c>null</c>.</param>
  /// <returns>URL (e.g. "https://example.com/files/k3f9x2qa/red-sneakers.jpg").</returns>
  public string GetUrl(string id, string name, string? token = null)
  {
    string url = $"{this.baseUrl}/{id}/{Uri.EscapeDataString(name)}";

    return token == null ? url : $"{url}?token={Uri.EscapeDataString(token)}";
  }
}
