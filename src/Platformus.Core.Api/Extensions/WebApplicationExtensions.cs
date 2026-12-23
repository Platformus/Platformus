// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Data.Extensions;

namespace Platformus.Core.Api.Extensions;

/// <summary>
/// Setup of the core API in the app pipeline.
/// </summary>
public static class WebApplicationExtensions
{
  /// <summary>
  /// Adds authentication, authorization, and the Magicalizer endpoints to the pipeline.
  /// </summary>
  /// <param name="app">Web application.</param>
  public static void UsePlatformusCoreApi(this WebApplication app)
  {
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMagicalizer();
  }

  /// <summary>
  /// Creates the database with all the tables, keys, indexes, and seed data if it doesn't exist, then reloads the
  /// configurations stored in it.
  /// It's for development and the first run, an existing database is updated with migrations.
  /// </summary>
  /// <param name="app">Web application.</param>
  public static async Task EnsurePlatformusDatabaseCreatedAsync(this WebApplication app)
  {
    using (IServiceScope scope = app.Services.CreateScope())
      if (!await scope.ServiceProvider.GetRequiredService<DbContext>().Database.EnsureCreatedAsync()) return;

    app.Configuration.ReloadPlatformusDatabase();
  }
}
