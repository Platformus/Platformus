// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Form handler service.
/// The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class FormHandlerService : EventPublishingService<int, Data.Entities.FormHandler, FormHandler, FormHandlerFilter>
{
  /// <summary>
  /// Creates the service.
  /// </summary>
  public FormHandlerService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.FormHandler, FormHandlerFilter>>? queryPrefilters = null, IValidator<FormHandler>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position within the form if it isn't set.
  /// </remarks>
  public override async Task<FormHandler> CreateAsync(FormHandler formHandler, CancellationToken cancellationToken = default)
  {
    int formId = formHandler.Form?.Id ?? 0;

    formHandler.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.FormHandler>(fh => fh.FormId == formId, fh => fh.Position, cancellationToken);
    return await base.CreateAsync(formHandler, cancellationToken);
  }
}
