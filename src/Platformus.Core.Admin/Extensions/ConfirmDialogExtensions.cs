// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Localization;
using Platformus.Core.Admin.Components;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of <see cref="ConfirmDialog"/>.
/// </summary>
public static class ConfirmDialogExtensions
{
  /// <summary>
  /// Asks to confirm a deletion, with the red Delete button.
  /// </summary>
  /// <param name="dialog">Dialog to show.</param>
  /// <param name="localizer">Localizer with the confirmation texts (e.g. the core one).</param>
  /// <returns><c>true</c> if the deletion is confirmed.</returns>
  public static async Task<bool> ShowDeleteConfirmationAsync(this ConfirmDialog dialog, IStringLocalizer localizer)
  {
    return await dialog.ShowDeleteConfirmationAsync(localizer, localizer["DeleteConfirmation.Title"]);
  }

  /// <summary>
  /// Asks to confirm a deletion of several items (e.g. the selected rows), with the red Delete button.
  /// </summary>
  /// <param name="dialog">Dialog to show.</param>
  /// <param name="localizer">Localizer with the confirmation texts (e.g. the core one).</param>
  /// <param name="count">Number of the items.</param>
  /// <returns><c>true</c> if the deletion is confirmed.</returns>
  public static async Task<bool> ShowDeleteConfirmationAsync(this ConfirmDialog dialog, IStringLocalizer localizer, int count)
  {
    return await dialog.ShowDeleteConfirmationAsync(localizer, count == 1 ? localizer["DeleteConfirmation.Title"] : localizer["DeleteConfirmation.Several.Title", count]);
  }

  private static async Task<bool> ShowDeleteConfirmationAsync(this ConfirmDialog dialog, IStringLocalizer localizer, string title)
  {
    return await dialog.ShowAsync(
      title,
      localizer["DeleteConfirmation.Message"],
      new ConfirmDialogOptions {
        YesButtonText = localizer["Delete"],
        YesButtonColor = ButtonColor.Danger,
        NoButtonText = localizer["Cancel"]
      }
    );
  }
}
