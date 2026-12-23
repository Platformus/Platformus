// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Button texts and color of a <see cref="ConfirmDialog"/>.
/// </summary>
public class ConfirmDialogOptions
{
  /// <summary>
  /// Text of the confirming button, "Yes" by default.
  /// </summary>
  public string YesButtonText { get; set; } = "Yes";

  /// <summary>
  /// Color of the confirming button (e.g. red for a deletion).
  /// </summary>
  public ButtonColor YesButtonColor { get; set; } = ButtonColor.Primary;

  /// <summary>
  /// Text of the canceling button, "No" by default.
  /// The canceling button is focused, so Enter doesn't confirm by accident.
  /// </summary>
  public string NoButtonText { get; set; } = "No";
}
