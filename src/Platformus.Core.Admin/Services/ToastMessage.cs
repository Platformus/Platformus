// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Toast to show.
/// </summary>
public class ToastMessage
{
  /// <summary>
  /// Type that sets the color, <see cref="ToastType.Info"/> by default.
  /// </summary>
  public ToastType Type { get; set; } = ToastType.Info;

  /// <summary>
  /// Title in the toast header.
  /// </summary>
  public string? Title { get; set; }

  /// <summary>
  /// Message. It can have several lines.
  /// </summary>
  public string? Message { get; set; }
}
