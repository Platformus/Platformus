// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Platformus.Content.Admin.ApiClients;
using Platformus.Content.Admin.Pages.Objects;
using Platformus.Content.Admin.Services;
using Platformus.Content.Api.Dto;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Content.Shared.Extensions;
using Platformus.Core.Admin;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Extensions;

namespace Platformus.Content.Admin;

/// <summary>
/// Content module of the admin panel: the objects, the menus, the forms, and the classes, with the built-in controls of
/// the member values. Its navigation menu has the items of the objects (one per class shown in the menu, at the top of
/// the menu or in the dropdown of its group), the Content dropdown with the menus and the forms (the classes of the
/// "Content" group are added to it, before a separator), and the classes in the Configuration dropdown.
/// </summary>
public class ContentAdminModule : PlatformusContentAdminModule
{
  /// <summary>
  /// Code of the Content dropdown (see <see cref="NavItem.Code"/>), it's also the group of the classes added to it.
  /// </summary>
  public const string ContentNavItemCode = "Content";

  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddAuthorizationCore(options => {
      options.AddPermissionPolicies(Permissions.ContentView, Permissions.ContentManage);
      options.AddPermissionPolicies(Permissions.DataModelView, Permissions.DataModelManage);
    });

    services.AddValidatorsFromAssemblyContaining<Api.Dto.Validators.ClassValidator>();
    services.AddScoped<IValidator<ObjectForm>, ObjectFormValidator>();
    services.AddScoped<ObjectApiClient>();
    services.AddScoped<DataModelApiClient>();
    services.AddScoped<FormHandlerTypeApiClient>();
    services.AddOptions<WebsiteOptions>().BindConfiguration(WebsiteOptions.SectionName);
    services.AddScoped<WebsiteUrlBuilder>();
  }

  /// <inheritdoc/>
  public override async Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
  {
    IApiClient1K<int, Class, ClassFilter> classApiClient = services.GetRequiredService<IApiClient1K<int, Class, ClassFilter>>();
    IStringLocalizer<Resources.Content> contentLocalizer = services.GetRequiredService<IStringLocalizer<Resources.Content>>();
    IStringLocalizer<Core.Admin.Resources.Core> coreLocalizer = services.GetRequiredService<IStringLocalizer<Core.Admin.Resources.Core>>();
    ClaimsPrincipal user = (await services.GetRequiredService<AuthenticationStateProvider>().GetAuthenticationStateAsync()).User;

    // The classes are needed for the objects, so they are not requested if the user can't see the objects anyway.
    // The objects of the hidden classes are opened from the objects they are related to (e.g. the posts from a
    // category), and the ones of the classes the user has no permissions for aren't shown.
    IEnumerable<Class> classes = (user.HasContentPermission() ? await classApiClient.GetAllAsync(sort: "pluralname", limit: 1000) ?? Enumerable.Empty<Class>() : [])
      .Where(c => c.IsShownInMenu && user.CanViewObjects(c.Code));

    List<NavElement> elements = new List<NavElement>();

    // A class is a top item of the menu, or an item of the dropdown of its group (it's merged with the other classes
    // and the items of the modules with the same code, e.g. "Studio", "Content", or "Configuration"). The classes
    // without the positions are the last ones (by their names). The classes are already the ones the user can see, so
    // the items aren't limited by the permissions.
    foreach (Class @class in classes)
    {
      NavItem item = new NavItem {
        Url = $"/objects/{@class.Slug}",
        Icon = string.IsNullOrWhiteSpace(@class.Icon) ? null : @class.Icon.Trim(),

        // A singleton class opens its object (e.g. "Home page"), the other ones the lists.
        Label = @class.IsSingleton ? @class.Name : @class.PluralName,
        Position = @class.Position ?? int.MaxValue
      };

      elements.Add(string.IsNullOrWhiteSpace(@class.Group) ? item : new NavItem { Code = @class.Group.Trim(), Label = @class.Group.Trim(), Position = item.Position, Items = [item] });
    }

    // The menus and the forms are after the classes of the Content group (e.g. the pages of a site) and a separator
    // (it's hidden if there are no such classes).
    elements.Add(
      new NavItem {
        Code = ContentNavItemCode,
        Icon = "collection",
        Label = contentLocalizer["Navigation.Content"],
        Position = 200,
        Items = [
          new NavSeparator { Position = 205 },
          new NavItem { Url = "/menus", Icon = "list-nested", Label = contentLocalizer["Menus"], Position = 210, Policy = Permissions.ContentView },
          new NavItem { Url = "/forms", Icon = "ui-checks", Label = contentLocalizer["Forms"], Position = 220, Policy = Permissions.ContentView }
        ]
      }
    );

    // The classes are in the shared Configuration dropdown (it's merged with the one of the core by the code).
    elements.Add(
      new NavItem {
        Code = NavItemCodes.Configuration,
        Label = coreLocalizer["Configuration"],
        Position = 600,
        Items = [new NavItem { Url = "/classes", Icon = "boxes", Label = contentLocalizer["Classes"], Position = 610, Policy = Permissions.DataModelView }]
      }
    );

    return elements;
  }
}
