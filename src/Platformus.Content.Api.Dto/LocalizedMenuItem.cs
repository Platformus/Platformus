// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Menu item localization for one culture. It's a part of the item, so it's changed with it (it has no API of its own).
/// </summary>
public class LocalizedMenuItem : IDto<Domain.Models.LocalizedMenuItem>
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
  /// Creates an empty DTO.
  /// </summary>
  public LocalizedMenuItem() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public LocalizedMenuItem(Domain.Models.LocalizedMenuItem localizedMenuItemModel)
  {
    this.MenuItem = localizedMenuItemModel.MenuItem == null ? null : new MenuItem(localizedMenuItemModel.MenuItem);
    this.Culture = localizedMenuItemModel.Culture == null ? null : new Culture(localizedMenuItemModel.Culture);
    this.Name = localizedMenuItemModel.Name;
  }

  /// <inheritdoc/>
  public Domain.Models.LocalizedMenuItem ToModel()
  {
    return new Domain.Models.LocalizedMenuItem {
      MenuItem = this.MenuItem?.ToModel(),
      Culture = this.Culture?.ToModel(),
      Name = this.Name
    };
  }
}
