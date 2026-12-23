// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for menu item localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedMenuItemFilter : IFilter
{
  /// <summary>
  /// Filters by menu item.
  /// </summary>
  public MenuItemFilter? MenuItem { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedMenuItemFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedMenuItemFilter(MenuItemFilter? menuItem = null, CultureFilter? culture = null, StringFilter? name = null)
  {
    this.MenuItem = menuItem;
    this.Culture = culture;
    this.Name = name;
  }
}
