// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net.Http.Headers;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Platformus.Core.Admin.ApiClients;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Extensions;
using Platformus.Core.Admin.Services;
using Platformus.Core.Admin.Services.Abstractions;
using Platformus.Core.Shared;

namespace Platformus.Core.Admin;

/// <summary>
/// Core module of the admin panel: the layout, the account pages, the file manager, the access, and the configuration,
/// with the API HTTP client (the access token and the error handlers), the authentication, and the API clients. It's
/// always added (see <see cref="Extensions.ServiceCollectionExtensions.AddPlatformusAdmin"/>).
/// </summary>
internal sealed class CoreAdminModule : PlatformusAdminModule
{
  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddOptions<TinyMCEOptions>().BindConfiguration(TinyMCEOptions.SectionName);
    services.AddOptions<FilesOptions>().BindConfiguration(FilesOptions.SectionName);
    services.AddOptions<BrandOptions>().BindConfiguration(BrandOptions.SectionName);
    services.AddScoped<ToastService>();
    services.AddValidatorsFromAssemblyContaining<Api.Dto.Validators.UserValidator>();
    services.AddAuthorizationCore(options => {
      options.AddPermissionPolicies(Permissions.FilesView, Permissions.FilesManage);
      options.AddPermissionPolicies(Permissions.AccessView, Permissions.AccessManage);
      options.AddPermissionPolicies(Permissions.ConfigurationView, Permissions.ConfigurationManage);
    });

    services.AddLocalization();
    services.AddScoped(sp => {
      // The API is at the root of the host, while the admin panel may be in a folder (e.g. "/admin/").
      Uri baseAddress = new Uri(new Uri(sp.GetRequiredService<NavigationManager>().BaseUri), "/");
      HttpClient httpClient = new HttpClient(
        new AccessTokenHandler(
          baseAddress,
          // The provider is resolved when it is needed, as it depends on the HTTP client itself.
          () => sp.GetRequiredService<ProfileAuthenticationStateProvider>(),
          new ApiErrorHandler(sp.GetRequiredService<ToastService>(), sp.GetRequiredService<IStringLocalizer<Resources.Core>>())
        )
      ) {
        BaseAddress = baseAddress
      };

      // The API uses the language of the admin panel (e.g. for the emails), not the one of the browser.
      if (!string.IsNullOrEmpty(CultureInfo.CurrentUICulture.Name))
        httpClient.DefaultRequestHeaders.AcceptLanguage.Add(new StringWithQualityHeaderValue(CultureInfo.CurrentUICulture.Name));

      return httpClient;
    });

    services.AddScoped<ProfileAuthenticationStateProvider>();
    services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<ProfileAuthenticationStateProvider>());
    services.AddScoped<IAuthService, AuthService>();
    services.AddScoped<ILocalStorageService, LocalStorageService>();
    services.AddScoped<IFilterMapper, FilterMapper>();
    services.AddScoped(typeof(IApiClient1K<,,>), typeof(ApiClient1K<,,>));
    services.AddScoped(typeof(IApiClient2K<,,,>), typeof(ApiClient2K<,,,>));
    services.AddScoped<FileApiClient>();
    services.AddScoped<AccessTokenApiClient>();
    services.AddScoped<AccountApiClient>();
    services.AddScoped<ProfileApiClient>();
    services.AddScoped<ICultureCache, CultureCache>();
    services.AddScoped<NavNotifier>();
  }

  /// <inheritdoc/>
  public override Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
  {
    IStringLocalizer<Resources.Core> coreLocalizer = services.GetRequiredService<IStringLocalizer<Resources.Core>>();

    return Task.FromResult<IEnumerable<NavElement>>([
      new NavItem { Url = "/file-manager", Icon = "files", Label = coreLocalizer["Files"], Position = 400, Policy = Permissions.FilesView },
      new NavItem {
        Code = NavItemCodes.Access,
        Icon = "shield-lock",
        Label = coreLocalizer["Access"],
        Position = 500,
        Items = [
          new NavItem { Url = "/users", Icon = "people-fill", Label = coreLocalizer["Users"], Position = 510, Policy = Permissions.AccessView },
          new NavItem { Url = "/roles", Icon = "diagram-3", Label = coreLocalizer["Roles"], Position = 520, Policy = Permissions.AccessView }
        ]
      },
      new NavItem {
        Code = NavItemCodes.Configuration,
        Icon = "gear",
        Label = coreLocalizer["Configuration"],
        Position = 600,
        Items = [
          new NavItem { Url = "/cultures", Icon = "translate", Label = coreLocalizer["Cultures"], Position = 620, Policy = Permissions.ConfigurationView },
          new NavItem { Url = "/configurations", Icon = "sliders", Label = coreLocalizer["Configurations"], Position = 630, Policy = Permissions.ConfigurationView }
        ]
      }
    ]);
  }
}
