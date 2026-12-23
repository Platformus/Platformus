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
/// Form field service.
/// The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class FieldService : EventPublishingService<int, Data.Entities.Field, Field, FieldFilter>
{
  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<Field>>? EventInclusions => [new InclusionBuilder<Field>().Add(f => f.LocalizedFields).Build()];

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FieldService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.Field, FieldFilter>>? queryPrefilters = null, IValidator<Field>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position within the form if it isn't set.
  /// </remarks>
  public override async Task<Field> CreateAsync(Field field, CancellationToken cancellationToken = default)
  {
    int formId = field.Form?.Id ?? 0;

    field.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.Field>(f => f.FormId == formId, f => f.Position, cancellationToken);
    return await base.CreateAsync(field, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Replaces all the localizations if they are set, otherwise keeps them.
  /// </remarks>
  public override async Task EditAsync(Field field, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.LocalizedField>? localizedFields = field.LocalizedFields?.Select(lf => lf.ToEntity()).ToList();

    field.LocalizedFields = null;

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(field, cancellationToken);

      if (localizedFields == null) return;

      localizedFields.ForEach(lf => lf.FieldId = field.Id);
      await this.dbContext.ReplaceAsync(lf => lf.FieldId == field.Id, localizedFields, cancellationToken);
    }, cancellationToken);
  }
}
