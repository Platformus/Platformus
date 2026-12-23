// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

namespace Platformus.Core.Data.Extensions;

/// <summary>
/// Integration of the configurations stored in the database.
/// </summary>
public static class ConfigurationExtensions
{
  /// <summary>
  /// Adds the configurations stored in the database.
  /// They override the JSON files and user secrets, but not the environment variables and command line arguments, so
  /// they still can be overridden on deployment.
  /// </summary>
  /// <param name="builder">Configuration builder.</param>
  /// <param name="optionsAction">Configures the database connection.</param>
  /// <param name="reloadInterval">
  /// How often to reload the configurations (e.g. when several servers share the database). Not reloaded if not set.
  /// </param>
  /// <param name="optional">Whether a missing database is ignored (e.g. if it's created on startup).</param>
  /// <returns>Same builder.</returns>
  public static IConfigurationBuilder AddPlatformusDatabase(this IConfigurationBuilder builder, Action<DbContextOptionsBuilder> optionsAction, TimeSpan? reloadInterval = null, bool optional = false)
  {
    DatabaseConfigurationSource source = new DatabaseConfigurationSource { OptionsAction = optionsAction, ReloadInterval = reloadInterval, Optional = optional };
    int index = builder.Sources.ToList().FindLastIndex(s => s is EnvironmentVariablesConfigurationSource { Prefix: null or "" });

    if (index == -1)
      builder.Add(source);

    else builder.Sources.Insert(index, source);

    return builder;
  }

  /// <summary>
  /// Reloads the configurations stored in the database. Call it after they are changed.
  /// </summary>
  /// <param name="configuration">App configuration.</param>
  public static void ReloadPlatformusDatabase(this IConfiguration configuration)
  {
    if (configuration is IConfigurationRoot configurationRoot)
      foreach (DatabaseConfigurationProvider provider in configurationRoot.Providers.OfType<DatabaseConfigurationProvider>())
        provider.Reload();
  }
}
