// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Platformus.Core.Shared;
using VariableEntity = Platformus.Core.Data.Entities.Variable;

namespace Platformus.Core.Data;

/// <summary>
/// Loads the configuration variables from the database as "{configuration code}:{variable code}" keys (case-insensitive).
/// If there are duplicates, the first one wins. The protected sections (see <see cref="ProtectedSections"/>) are ignored.
/// </summary>
public class DatabaseConfigurationProvider : ConfigurationProvider, IDisposable
{
  private readonly DatabaseConfigurationSource source;
  private readonly Timer? timer;

  /// <summary>
  /// Creates the provider, starting the periodic reload if <see cref="DatabaseConfigurationSource.ReloadInterval"/> is set.
  /// </summary>
  /// <param name="source">Source with the connection settings.</param>
  public DatabaseConfigurationProvider(DatabaseConfigurationSource source)
  {
    this.source = source;

    if (source.ReloadInterval != null)
      this.timer = new Timer(_ => this.TryReload(), null, source.ReloadInterval.Value, source.ReloadInterval.Value);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// If the source is optional, a missing database gives no variables instead of an exception.
  /// </remarks>
  public override void Load()
  {
    try
    {
      this.Data = this.LoadVariables();
    }

    catch when (this.source.Optional)
    {
      this.Data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }
  }

  /// <summary>
  /// Reloads the variables and notifies the subscribers, so <c>IOptionsMonitor</c> and <c>IOptionsSnapshot</c> get the
  /// new values.
  /// </summary>
  public void Reload()
  {
    this.Load();
    this.OnReload();
  }

  /// <summary>
  /// Stops the periodic reload.
  /// </summary>
  public void Dispose()
  {
    this.timer?.Dispose();
  }

  private Dictionary<string, string?> LoadVariables()
  {
    DbContextOptionsBuilder<DatabaseConfigurationDbContext> optionsBuilder = new DbContextOptionsBuilder<DatabaseConfigurationDbContext>();

    this.source.OptionsAction(optionsBuilder);

    using DatabaseConfigurationDbContext dbContext = new DatabaseConfigurationDbContext(optionsBuilder.Options);

    return dbContext.Set<VariableEntity>()
      .AsNoTracking()
      .Select(v => new { ConfigurationCode = v.Configuration!.Code, v.Code, v.Value })
      .AsEnumerable()
      .Where(v => !string.IsNullOrEmpty(v.ConfigurationCode) && !string.IsNullOrEmpty(v.Code) && !ProtectedSections.Contains(v.ConfigurationCode))
      .GroupBy(v => ConfigurationPath.Combine(v.ConfigurationCode, v.Code), StringComparer.OrdinalIgnoreCase)
      .ToDictionary(g => g.Key, g => g.First().Value, StringComparer.OrdinalIgnoreCase);
  }

  private void TryReload()
  {
    // The previous values are kept if the database is temporarily unavailable.
    try
    {
      this.Reload();
    }

    catch
    {
    }
  }
}
