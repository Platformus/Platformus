// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Menu item. It can contain nested items.
/// </summary>
[Magicalized("/api/v1/menu-items")]
[AuthorizedOnly($"{nameof(MenuItem)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(MenuItem)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(MenuItem)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(MenuItem)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(MenuItem)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class MenuItem : IDto<Domain.Models.MenuItem>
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
  /// Creates an empty DTO.
  /// </summary>
  public MenuItem() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public MenuItem(Domain.Models.MenuItem menuItemModel)
  {
    this.Id = menuItemModel.Id;
    this.Menu = menuItemModel.Menu == null ? null : new Menu(menuItemModel.Menu);
    this.Parent = menuItemModel.Parent == null ? null : new MenuItem(menuItemModel.Parent);
    this.Url = menuItemModel.Url;
    this.Position = menuItemModel.Position;
    this.LocalizedMenuItems = menuItemModel.LocalizedMenuItems?.Select(lmi => new LocalizedMenuItem(lmi)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included.
  /// </remarks>
  public Domain.Models.MenuItem ToModel()
  {
    return new Domain.Models.MenuItem {
      Id = this.Id,
      Menu = this.Menu?.ToModel(),
      Parent = this.Parent?.ToModel(),
      Url = this.Url,
      Position = this.Position,
      LocalizedMenuItems = this.LocalizedMenuItems?.Select(lmi => lmi.ToModel()),
    };
  }

  /// <summary>
  /// Returns the localization for the current culture, adding an empty one if it is missing.
  /// </summary>
  public LocalizedMenuItem Localized()
  {
    return this.Localized(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedMenuItems"/> if it is missing.
  /// </summary>
  public LocalizedMenuItem Localized(string cultureId)
  {
    LocalizedMenuItem? localizedMenuItem = this.LocalizedMenuItems?.FirstOrDefault(lmi => lmi.Culture?.Id == cultureId);

    if (localizedMenuItem != null)
      return localizedMenuItem;

    localizedMenuItem = new LocalizedMenuItem { Culture = new Culture { Id = cultureId } };
    this.LocalizedMenuItems = (this.LocalizedMenuItems ?? Enumerable.Empty<LocalizedMenuItem>()).Append(localizedMenuItem).ToList();
    return localizedMenuItem;
  }
}
