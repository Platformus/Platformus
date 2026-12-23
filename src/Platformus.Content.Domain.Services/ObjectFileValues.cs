// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Values of a file of an object (the value of an image or file member): "id", "name", "url" (the absolute URL, see
/// <c>FileUrlBuilder</c>), "contentType", "size", "isPrivate", and "alt" (the alternative text in the culture, or the
/// ones of all the cultures). It's a type of its own, so the API can add the token of a private file to its URL.
/// </summary>
public class ObjectFileValues : Dictionary<string, object?>
{
  /// <summary>
  /// Key of the file ID.
  /// </summary>
  public const string Id = "id";

  /// <summary>
  /// Key of the name of the file.
  /// </summary>
  public const string Name = "name";

  /// <summary>
  /// Key of the URL of the file.
  /// </summary>
  public const string Url = "url";

  /// <summary>
  /// Key of whether the file is private.
  /// </summary>
  public const string IsPrivate = "isPrivate";
}
