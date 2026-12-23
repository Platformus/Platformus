// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Platformus.Core.Data;

/// <summary>
/// Adds the variables of the configurations stored in the database to <see cref="IConfiguration"/>.
/// The configuration code is the section and the variable code is the key (e.g. "Smtp:Host").
/// </summary>
public class DatabaseConfigurationSource : IConfigurationSource
{
  /// <summary>
  /// Configures the database connection (e.g. <c>options => options.UseSqlServer(connectionString)</c>).
  /// </summary>
  public Action<DbContextOptionsBuilder> OptionsAction { get; set; } = default!;

  /// <summary>
  /// How often the variables are reloaded (e.g. when the app runs on several servers). Not reloaded if not set.
  /// </summary>
  public TimeSpan? ReloadInterval { get; set; }

  /// <summary>
  /// Whether a missing database (or its tables) gives no variables instead of an exception.
  /// </summary>
  public bool Optional { get; set; }

  /// <inheritdoc/>
  public IConfigurationProvider Build(IConfigurationBuilder builder)
  {
    return new DatabaseConfigurationProvider(this);
  }
}
