// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Installation.Api.Services.Abstractions;

namespace Platformus.Installation.Api.Extensions;

/// <summary>
/// Installation on startup.
/// </summary>
public static class WebApplicationExtensions
{
  /// <summary>
  /// Creates the administrator from the configuration if there are no users. Call it after the database is created.
  /// </summary>
  /// <param name="app">Web application.</param>
  public static async Task InstallPlatformusAsync(this WebApplication app)
  {
    using IServiceScope scope = app.Services.CreateScope();

    await scope.ServiceProvider.GetRequiredService<IInstaller>().InstallAsync();
  }
}
