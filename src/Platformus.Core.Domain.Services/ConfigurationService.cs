// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Models;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Services;

/// <summary>
/// Configuration service.
/// Reloads the database configuration provider after changes, so <c>IConfiguration</c> gets them at once.
/// </summary>
public class ConfigurationService : Service<int, Data.Entities.Configuration, Configuration, ConfigurationFilter>
{
  private readonly IConfiguration appConfiguration;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ConfigurationService(DbContext dbContext, IConfiguration appConfiguration, IEnumerable<IQueryPrefilter<Data.Entities.Configuration, ConfigurationFilter>>? queryPrefilters = null, IValidator<Configuration>? validator = null) : base(dbContext, queryPrefilters, validator)
  {
    this.appConfiguration = appConfiguration;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position if it isn't set.
  /// </remarks>
  public override async Task<Configuration> CreateAsync(Configuration configuration, CancellationToken cancellationToken = default)
  {
    configuration.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.Configuration>(c => true, c => c.Position, cancellationToken);

    Configuration result = await base.CreateAsync(configuration, cancellationToken);

    this.appConfiguration.ReloadPlatformusDatabase();
    return result;
  }

  /// <inheritdoc/>
  public override async Task EditAsync(Configuration configuration, CancellationToken cancellationToken = default)
  {
    await base.EditAsync(configuration, cancellationToken);
    this.appConfiguration.ReloadPlatformusDatabase();
  }

  /// <inheritdoc/>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    await base.DeleteAsync(id, cancellationToken);
    this.appConfiguration.ReloadPlatformusDatabase();
  }
}
