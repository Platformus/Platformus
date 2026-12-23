// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Menus;

/// <summary>
/// Menu of the site, the model of the menu view (see <see cref="MenuViewComponent"/>).
/// </summary>
public class MenuViewModel
{
  /// <summary>
  /// Menu code.
  /// </summary>
  public string Code { get; init; } = string.Empty;

  /// <summary>
  /// CSS class added to the "menu" one (e.g. "header__menu"), or <c>null</c>.
  /// </summary>
  public string? AdditionalCssClass { get; init; }

  /// <summary>
  /// Top-level items.
  /// </summary>
  public IReadOnlyList<MenuItemViewModel> MenuItems { get; init; } = [];
}
