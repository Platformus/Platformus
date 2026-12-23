// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Services;

/// <summary>
/// Culture service. There is one default culture, so the other ones stop being default when a culture is made
/// default. The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>), e.g. the request localization is updated by
/// them.
/// </summary>
public class CultureService : EventPublishingService<string, Data.Entities.Culture, Culture, CultureFilter>
{
  /// <summary>
  /// Creates the service.
  /// </summary>
  public CultureService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.Culture, CultureFilter>>? queryPrefilters = null, IValidator<Culture>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The other cultures stop being default if the created one is default (in the same transaction, so the event is
  /// published with the single default culture).
  /// </remarks>
  public override async Task<Culture> CreateAsync(Culture culture, CancellationToken cancellationToken = default)
  {
    Culture? createdCulture = null;

    await this.dbContext.InTransactionAsync(async () => {
      await this.KeepSingleDefaultAsync(culture, cancellationToken);
      createdCulture = await base.CreateAsync(culture, cancellationToken);
    }, cancellationToken);

    return createdCulture!;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The other cultures stop being default if the edited one is default (in the same transaction, so the event is
  /// published with the single default culture).
  /// </remarks>
  public override async Task EditAsync(Culture culture, CancellationToken cancellationToken = default)
  {
    await this.dbContext.InTransactionAsync(async () => {
      await this.KeepSingleDefaultAsync(culture, cancellationToken);
      await base.EditAsync(culture, cancellationToken);
    }, cancellationToken);
  }

  private async Task KeepSingleDefaultAsync(Culture culture, CancellationToken cancellationToken)
  {
    if (!culture.IsDefault)
      return;

    await this.dbContext.Set<Data.Entities.Culture>()
      .Where(c => c.Id != culture.Id && c.IsDefault)
      .ExecuteUpdateAsync(s => s.SetProperty(c => c.IsDefault, false), cancellationToken);
  }
}
