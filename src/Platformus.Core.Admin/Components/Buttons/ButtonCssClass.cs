// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Builds the Bootstrap classes of the buttons, so the components don't repeat them.
/// </summary>
public static class ButtonCssClass
{
  /// <summary>
  /// Returns the classes of a button (e.g. "btn btn-primary btn-sm").
  /// The main actions (the primary and danger colors) are filled, the other buttons are outlined.
  /// </summary>
  public static string Get(ButtonColor color, ButtonSize size = ButtonSize.Default)
  {
    return Build(color, isOutline: color != ButtonColor.Primary && color != ButtonColor.Danger, size);
  }

  /// <summary>
  /// Returns the classes of an outlined button of any color (e.g. "btn btn-outline-primary btn-sm").
  /// </summary>
  public static string GetOutline(ButtonColor color, ButtonSize size = ButtonSize.Default)
  {
    return Build(color, isOutline: true, size);
  }

  private static string Build(ButtonColor color, bool isOutline, ButtonSize size)
  {
    string colorClass = $"btn-{(isOutline ? "outline-" : null)}{color.ToString().ToLowerInvariant()}";

    return size == ButtonSize.Small ? $"btn {colorClass} btn-sm" : $"btn {colorClass}";
  }
}
