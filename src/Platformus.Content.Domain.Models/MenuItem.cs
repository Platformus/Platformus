// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Menu item. It can contain nested items.
/// </summary>
public class MenuItem : IModel<Data.Entities.MenuItem, MenuItemFilter>
{
  /// <summary>
  /// Menu item ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Menu the item belongs to.
  /// </summary>
  public Menu? Menu { get; set; }

  /// <summary>
  /// Parent item, or <c>null</c> on the top level.
  /// </summary>
  public MenuItem? Parent { get; set; }

  /// <summary>
  /// Ancestor IDs separated by slashes (e.g. "/1/5/", or "/" on the top level).
  /// Set on creation and used to find all the nested items.
  /// </summary>
  public string? Path { get; set; }

  /// <summary>
  /// URL the item links to.
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Sort order among the siblings. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Localizations (the item name in each culture).
  /// </summary>
  public IEnumerable<LocalizedMenuItem>? LocalizedMenuItems { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public MenuItem() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public MenuItem(Data.Entities.MenuItem menuItemEntity) : this(menuItemEntity, mapMenu: true, mapLocalizedMenuItems: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public MenuItem(Data.Entities.MenuItem menuItemEntity, bool mapMenu = true, bool mapLocalizedMenuItems = true)
  {
    this.Id = menuItemEntity.Id;
    this.Menu = mapMenu ? menuItemEntity.Menu == null ? new Menu { Id = menuItemEntity.MenuId } : new Menu(menuItemEntity.Menu, mapMenuItems: false) : null;
    this.Parent = menuItemEntity.ParentId == null ? null : menuItemEntity.Parent == null ? new MenuItem { Id = (int)menuItemEntity.ParentId } : new MenuItem(menuItemEntity.Parent, mapMenu: false, mapLocalizedMenuItems: mapLocalizedMenuItems);
    this.Path = menuItemEntity.Path;
    this.Url = menuItemEntity.Url;
    this.Position = menuItemEntity.Position;
    this.LocalizedMenuItems = mapLocalizedMenuItems ? menuItemEntity.LocalizedMenuItems?.Select(lmi => new LocalizedMenuItem(lmi, mapMenuItem: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included, other related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.MenuItem ToEntity()
  {
    return new Data.Entities.MenuItem {
      Id = this.Id,
      MenuId = this.Menu?.Id ?? 0,
      ParentId = this.Parent?.Id,
      Path = this.Path!,
      Url = this.Url,
      Position = this.Position ?? 0,
      LocalizedMenuItems = this.LocalizedMenuItems?.Select(lmi => lmi.ToEntity()).ToList(),
    };
  }
}
