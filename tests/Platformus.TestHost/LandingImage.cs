// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.TestHost;

/// <summary>
/// Image of a landing page.
/// </summary>
public class LandingImage
{
  /// <summary>
  /// ID of the file.
  /// </summary>
  public string? Id { get; set; }

  /// <summary>
  /// URL of the file.
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Content type of the file.
  /// </summary>
  public string? ContentType { get; set; }

  /// <summary>
  /// Alternative text in the current culture.
  /// </summary>
  public string? Alt { get; set; }
}
