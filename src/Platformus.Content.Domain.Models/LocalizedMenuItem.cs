// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Menu item localization for one culture.
/// </summary>
public class LocalizedMenuItem : IModel<Data.Entities.LocalizedMenuItem, LocalizedMenuItemFilter>
{
  /// <summary>
  /// Localized menu item.
  /// </summary>
  public MenuItem? MenuItem { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Menu item name in this culture.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public LocalizedMenuItem() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedMenuItem(Data.Entities.LocalizedMenuItem localizedMenuItemEntity) : this(localizedMenuItemEntity, mapMenuItem: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedMenuItem(Data.Entities.LocalizedMenuItem localizedMenuItemEntity, bool mapMenuItem = true, bool mapCulture = true)
  {
    this.MenuItem = mapMenuItem ? localizedMenuItemEntity.MenuItem == null ? new MenuItem { Id = localizedMenuItemEntity.MenuItemId } : new MenuItem(localizedMenuItemEntity.MenuItem, mapLocalizedMenuItems: false) : null;
    this.Culture = mapCulture ? localizedMenuItemEntity.Culture == null ? new Culture { Id = localizedMenuItemEntity.CultureId } : new Culture(localizedMenuItemEntity.Culture) : null;
    this.Name = localizedMenuItemEntity.Name;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedMenuItem ToEntity()
  {
    return new Data.Entities.LocalizedMenuItem {
      MenuItemId = this.MenuItem?.Id ?? 0,
      CultureId = this.Culture!.Id,
      Name = this.Name!
    };
  }
}
