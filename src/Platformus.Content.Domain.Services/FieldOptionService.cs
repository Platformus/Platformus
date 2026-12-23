// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Field option service.
/// The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class FieldOptionService : EventPublishingService<int, Data.Entities.FieldOption, FieldOption, FieldOptionFilter>
{
  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<FieldOption>>? EventInclusions => [new InclusionBuilder<FieldOption>().Add(fo => fo.LocalizedFieldOptions).Build()];

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FieldOptionService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.FieldOption, FieldOptionFilter>>? queryPrefilters = null, IValidator<FieldOption>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position within the field if it isn't set.
  /// </remarks>
  public override async Task<FieldOption> CreateAsync(FieldOption fieldOption, CancellationToken cancellationToken = default)
  {
    int fieldId = fieldOption.Field?.Id ?? 0;

    fieldOption.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.FieldOption>(fo => fo.FieldId == fieldId, fo => fo.Position, cancellationToken);
    return await base.CreateAsync(fieldOption, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Replaces all the localizations if they are set, otherwise keeps them.
  /// </remarks>
  public override async Task EditAsync(FieldOption fieldOption, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.LocalizedFieldOption>? localizedFieldOptions = fieldOption.LocalizedFieldOptions?.Select(lfo => lfo.ToEntity()).ToList();

    fieldOption.LocalizedFieldOptions = null;

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(fieldOption, cancellationToken);

      if (localizedFieldOptions == null) return;

      localizedFieldOptions.ForEach(lfo => lfo.FieldOptionId = fieldOption.Id);
      await this.dbContext.ReplaceAsync(lfo => lfo.FieldOptionId == fieldOption.Id, localizedFieldOptions, cancellationToken);
    }, cancellationToken);
  }
}
