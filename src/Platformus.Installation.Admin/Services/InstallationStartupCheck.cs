// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Admin.Services.Abstractions;
using Platformus.Installation.Admin.Pages;

namespace Platformus.Installation.Admin.Services;

/// <summary>
/// Shows the installation page while the app isn't installed.
/// If the API is unavailable, the admin panel is shown as usual.
/// </summary>
public class InstallationStartupCheck : IStartupCheck
{
  private readonly InstallationApiClient installationApiClient;

  /// <summary>
  /// Creates the startup check.
  /// </summary>
  public InstallationStartupCheck(InstallationApiClient installationApiClient)
  {
    this.installationApiClient = installationApiClient;
  }

  /// <inheritdoc/>
  public async Task<Type?> CheckAsync()
  {
    return await this.installationApiClient.GetAsync() == false ? typeof(InstallationPage) : null;
  }
}
