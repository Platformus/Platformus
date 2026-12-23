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
/// Variable service.
/// Reloads the database configuration provider after changes, so <c>IConfiguration</c> gets them at once.
/// </summary>
public class VariableService : Service<int, Data.Entities.Variable, Variable, VariableFilter>
{
  private readonly IConfiguration appConfiguration;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public VariableService(DbContext dbContext, IConfiguration appConfiguration, IEnumerable<IQueryPrefilter<Data.Entities.Variable, VariableFilter>>? queryPrefilters = null, IValidator<Variable>? validator = null) : base(dbContext, queryPrefilters, validator)
  {
    this.appConfiguration = appConfiguration;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position within the configuration if it isn't set.
  /// </remarks>
  public override async Task<Variable> CreateAsync(Variable variable, CancellationToken cancellationToken = default)
  {
    int configurationId = variable.Configuration?.Id ?? 0;

    variable.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.Variable>(v => v.ConfigurationId == configurationId, v => v.Position, cancellationToken);

    Variable result = await base.CreateAsync(variable, cancellationToken);

    this.appConfiguration.ReloadPlatformusDatabase();
    return result;
  }

  /// <inheritdoc/>
  public override async Task EditAsync(Variable variable, CancellationToken cancellationToken = default)
  {
    await base.EditAsync(variable, cancellationToken);
    this.appConfiguration.ReloadPlatformusDatabase();
  }

  /// <inheritdoc/>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    await base.DeleteAsync(id, cancellationToken);
    this.appConfiguration.ReloadPlatformusDatabase();
  }
}
