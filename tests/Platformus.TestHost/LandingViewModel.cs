// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.TestHost;

/// <summary>
/// Model type of the template of the landing pages of the site tests (the properties match the member codes).
/// </summary>
public class LandingViewModel
{
  /// <summary>
  /// Object ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Code of the class.
  /// </summary>
  public string? ClassCode { get; set; }

  /// <summary>
  /// Title in the current culture.
  /// </summary>
  public string? Title { get; set; }

  /// <summary>
  /// Image.
  /// </summary>
  public LandingImage? Image { get; set; }
}
