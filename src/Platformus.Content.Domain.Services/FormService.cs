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
/// Form service. The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class FormService : EventPublishingService<int, Data.Entities.Form, Form, FormFilter>
{
  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<Form>>? EventInclusions => [new InclusionBuilder<Form>().Add(f => f.LocalizedForms).Build()];

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FormService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.Form, FormFilter>>? queryPrefilters = null, IValidator<Form>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Replaces all the localizations if they are set, otherwise keeps them.
  /// </remarks>
  public override async Task EditAsync(Form form, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.LocalizedForm>? localizedForms = form.LocalizedForms?.Select(lf => lf.ToEntity()).ToList();

    form.LocalizedForms = null;

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(form, cancellationToken);

      if (localizedForms == null) return;

      localizedForms.ForEach(lf => lf.FormId = form.Id);
      await this.dbContext.ReplaceAsync(lf => lf.FormId == form.Id, localizedForms, cancellationToken);
    }, cancellationToken);
  }
}
