// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for menus. Only the conditions that are set are applied.
/// </summary>
public class MenuFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by maximum depth.
  /// </summary>
  public IntegerFilter? MaxDepth { get; set; }

  /// <summary>
  /// Filters by menu items (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<MenuItemFilter>? MenuItems { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public MenuFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public MenuFilter(IntegerFilter? id = null, StringFilter? name = null, StringFilter? code = null, IntegerFilter? maxDepth = null, EnumerableFilter<MenuItemFilter>? menuItems = null)
  {
    this.Id = id;
    this.Name = name;
    this.Code = code;
    this.MaxDepth = maxDepth;
    this.MenuItems = menuItems;
  }
}
