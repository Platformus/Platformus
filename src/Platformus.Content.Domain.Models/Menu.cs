// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Menu (e.g. main menu).
/// </summary>
public class Menu : IModel<Data.Entities.Menu, MenuFilter>
{
  /// <summary>
  /// Menu ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code (e.g. "Main").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Maximum nesting level of the items (1 allows top-level items only).
  /// </summary>
  public int MaxDepth { get; set; }

  /// <summary>
  /// Items of all levels.
  /// </summary>
  public IEnumerable<MenuItem>? MenuItems { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Menu() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Menu(Data.Entities.Menu menu) : this(menu, mapMenuItems: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Menu(Data.Entities.Menu menu, bool mapMenuItems = true)
  {
    this.Id = menu.Id;
    this.Name = menu.Name;
    this.Code = menu.Code;
    this.MaxDepth = menu.MaxDepth;
    this.MenuItems = mapMenuItems ? menu.MenuItems?.Select(mi => new MenuItem(mi, mapMenu: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.Menu ToEntity()
  {
    return new Data.Entities.Menu {
      Id = this.Id,
      Name = this.Name!,
      Code = this.Code!,
      MaxDepth = this.MaxDepth
    };
  }
}
