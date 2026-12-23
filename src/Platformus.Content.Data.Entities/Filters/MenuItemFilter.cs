// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for menu items. Only the conditions that are set are applied.
/// </summary>
public class MenuItemFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by menu.
  /// </summary>
  public MenuFilter? Menu { get; set; }

  /// <summary>
  /// Filters by parent item.
  /// </summary>
  public MenuItemFilter? Parent { get; set; }

  /// <summary>
  /// Filters by URL.
  /// </summary>
  public StringFilter? Url { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by localized menu items (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<LocalizedMenuItemFilter>? LocalizedMenuItems { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public MenuItemFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public MenuItemFilter(IntegerFilter? id = null, MenuFilter? menu = null, MenuItemFilter? parent = null, StringFilter? url = null, IntegerFilter? position = null, EnumerableFilter<LocalizedMenuItemFilter>? localizedMenuItems = null)
  {
    this.Id = id;
    this.Menu = menu;
    this.Parent = parent;
    this.Url = url;
    this.Position = position;
    this.LocalizedMenuItems = localizedMenuItems;
  }
}
