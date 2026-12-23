// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Admin;
using Platformus.Core.Admin.Services.Abstractions;
using Platformus.Installation.Admin.Services;

namespace Platformus.Installation.Admin;

/// <summary>
/// Installation module of the admin panel: the installation check, which shows the installation page while the app
/// isn't installed.
/// </summary>
public class InstallationAdminModule : PlatformusAdminModule
{
  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddScoped<InstallationApiClient>();
    services.AddScoped<IStartupCheck, InstallationStartupCheck>();
  }
}
