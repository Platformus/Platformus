// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;

namespace Platformus.Website.Menus;

/// <summary>
/// Renders a menu by its code (e.g. <c>&lt;vc:menu code="Main" additional-css-class="header__menu" /&gt;</c> or
/// <c>@await Component.InvokeAsync("Menu", new { code = "Main" })</c>) as the nested blocks of the links with the BEM
/// classes, so each level can be styled: "menu", "menu__items", "menu__item", and "menu__item-name" on the top level,
/// "menu__items-level-2", "menu__item-level-2" etc. on the nested ones, with the "--active" modifiers for the item of
/// the current page and its ancestors.
/// The views can be replaced by the app's ones: "Views/Shared/Components/Menu/Default.cshtml" (the menu,
/// <see cref="MenuViewModel"/>) and "Views/Shared/_MenuItem.cshtml" (an item with its nested ones, <see cref="MenuItemViewModel"/>).
/// Nothing is rendered if there is no such menu.
/// </summary>
public class MenuViewComponent : ViewComponent
{
  private readonly IService<int, MenuItem, MenuItemFilter> menuItemService;
  private readonly WebsiteOptions options;

  /// <summary>
  /// Creates the view component.
  /// </summary>
  public MenuViewComponent(IService<int, MenuItem, MenuItemFilter> menuItemService, IOptions<WebsiteOptions> options)
  {
    this.menuItemService = menuItemService;
    this.options = options.Value;
  }

  /// <summary>
  /// Renders the menu.
  /// </summary>
  /// <param name="code">Menu code.</param>
  /// <param name="additionalCssClass">CSS class added to the "menu" one (e.g. "header__menu").</param>
  /// <returns>The menu, or nothing if there is no such menu.</returns>
  public async Task<IViewComponentResult> InvokeAsync(string code, string? additionalCssClass = null)
  {
    List<MenuItem> menuItems = (await this.menuItemService.GetAllAsync(
      new MenuItemFilter { Menu = new MenuFilter { Code = new StringFilter { Equals = code } } },
      [new Sorting<MenuItem>(true, mi => mi.Position)],
      inclusions: [new InclusionBuilder<MenuItem>().Add(mi => mi.LocalizedMenuItems).Build()],
      cancellationToken: this.HttpContext.RequestAborted
    )).ToList();

    if (menuItems.Count == 0)
      return this.Content(string.Empty);

    return this.View(new MenuViewModel {
      Code = code,
      AdditionalCssClass = additionalCssClass,
      MenuItems = this.ToModels(menuItems, null, 1, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
    });
  }

  private List<MenuItemViewModel> ToModels(List<MenuItem> menuItems, int? parentId, int level, string cultureId)
  {
    return menuItems.Where(mi => mi.Parent?.Id == parentId).Select(mi => {
      List<MenuItemViewModel> children = this.ToModels(menuItems, mi.Id, level + 1, cultureId);
      string? url = mi.Url == null ? null : WebsiteUrls.AddCurrentCulture(mi.Url, this.options);

      return new MenuItemViewModel {

        // The name is in the current culture, or in any other one if it's missing.
        Name = mi.LocalizedMenuItems?.FirstOrDefault(lmi => lmi.Culture?.Id == cultureId)?.Name ?? mi.LocalizedMenuItems?.FirstOrDefault()?.Name ?? string.Empty,
        Url = url,
        IsActive = url == this.HttpContext.Request.Path.Value || children.Any(c => c.IsActive),
        Level = level,
        MenuItems = children
      };
    }).ToList();
  }
}
