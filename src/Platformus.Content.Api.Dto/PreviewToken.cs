// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Token of the preview of an object: the website shows the object by its URL with the token (e.g.
/// "/about?preview=1767225600.Kx3v...") even if it isn't published, for a day.
/// </summary>
public class PreviewToken
{
  /// <summary>
  /// Value of the "preview" parameter of the URL.
  /// </summary>
  public string? Token { get; set; }
}
