// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Menus;

/// <summary>
/// Item of a menu of the site, the model of the "_MenuItem" view (see <see cref="MenuViewComponent"/>).
/// </summary>
public class MenuItemViewModel
{
  /// <summary>
  /// Name in the current culture.
  /// </summary>
  public string Name { get; init; } = string.Empty;

  /// <summary>
  /// URL, with the current culture if the URLs of the site start with the cultures (e.g. "/uk/about").
  /// </summary>
  public string? Url { get; init; }

  /// <summary>
  /// Whether it's the item of the current page, or of one of its nested items (e.g. to highlight the section).
  /// </summary>
  public bool IsActive { get; init; }

  /// <summary>
  /// Nesting level, 1 on the top level. The CSS classes of the nested items have it (e.g. "menu__item-level-2").
  /// </summary>
  public int Level { get; init; }

  /// <summary>
  /// Nested items.
  /// </summary>
  public IReadOnlyList<MenuItemViewModel> MenuItems { get; init; } = [];
}
