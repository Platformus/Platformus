// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Domain.Services;
using Platformus.Installation.Api.Services;
using Platformus.Installation.Api.Services.Abstractions;

namespace Platformus.Installation.Api;

/// <summary>
/// Installation module: the installer and its options. The installation is run by <c>app.InstallPlatformusAsync()</c>.
/// </summary>
public class InstallationModule : PlatformusModule
{
  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddOptions<InstallationOptions>().BindConfiguration(InstallationOptions.SectionName);
    services.AddScoped<IInstaller, Installer>();
  }
}
