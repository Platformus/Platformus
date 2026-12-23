// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Data.Entities.Abstractions;
using Magicalizer.Domain.Models.Abstractions;
using Magicalizer.Domain.Services;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Domain.Services.Events;

/// <summary>
/// Service that publishes the events of the model changes (see <see cref="ModelEvent{TModel}"/>). A module derives its
/// service from it for the models whose changes are interesting outside (e.g. the content), but not for the system or
/// sensitive ones.
/// The events are published after the changes are saved (after the transaction, if there is one), with the models
/// loaded with <see cref="EventInclusions"/> (e.g. a menu item with its localizations).
/// </summary>
/// <typeparam name="TKey">Primary key type.</typeparam>
/// <typeparam name="TEntity">Entity type.</typeparam>
/// <typeparam name="TModel">Model type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public class EventPublishingService<TKey, TEntity, TModel, TFilter> : Service<TKey, TEntity, TModel, TFilter>
  where TEntity : class, IEntity, new()
  where TModel : class, IModel<TEntity>
  where TFilter : class, IFilter
{
  /// <summary>
  /// Publisher of the events.
  /// </summary>
  protected readonly IEventPublisher eventPublisher;

  /// <summary>
  /// Related models the models of the events are loaded with (e.g. the localizations), none by default.
  /// </summary>
  protected virtual IEnumerable<IInclusion<TModel>>? EventInclusions => null;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public EventPublishingService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<TEntity, TFilter>>? queryPrefilters = null, IValidator<TModel>? validator = null) : base(dbContext, queryPrefilters, validator)
  {
    this.eventPublisher = eventPublisher;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the created model.
  /// </remarks>
  public override async Task<TModel> CreateAsync(TModel model, CancellationToken cancellationToken = default)
  {
    TModel createdModel = await base.CreateAsync(model, cancellationToken);

    await this.PublishAsync(ModelEventAction.Created, (TKey)this.GetKeyValues(createdModel)[0]!);
    return createdModel;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the model loaded again, so it has the saved values rather than the given ones (that can
  /// be partial).
  /// </remarks>
  public override async Task EditAsync(TModel model, CancellationToken cancellationToken = default)
  {
    await base.EditAsync(model, cancellationToken);
    await this.PublishAsync(ModelEventAction.Edited, (TKey)this.GetKeyValues(model)[0]!);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the model as it was before the deletion.
  /// </remarks>
  public override async Task DeleteAsync(TKey id, CancellationToken cancellationToken = default)
  {
    TModel? model = await this.GetByIdAsync(id, this.EventInclusions, cancellationToken);

    await base.DeleteAsync(id, cancellationToken);

    if (model != null)
      await this.eventPublisher.PublishAsync(new ModelEvent<TModel>(ModelEventAction.Deleted, model) { AffectsContent = this.AffectsContent(ModelEventAction.Deleted) });
  }

  /// <summary>
  /// Returns whether the change of the model changes the content (see <see cref="IEvent.AffectsContent"/>), so the
  /// caches of it are cleared. Always by default.
  /// </summary>
  /// <param name="action">What happened to the model.</param>
  /// <returns><c>true</c> if the change of the model changes the content.</returns>
  protected virtual bool AffectsContent(ModelEventAction action) => true;

  /// <summary>
  /// Publishes the event of the created or edited model, for the changes saved without the base methods (e.g. by
  /// <c>ExecuteUpdateAsync</c>). The model is loaded after the changes are saved (e.g. the localizations are saved
  /// after the model itself).
  /// </summary>
  /// <param name="action">Created or edited.</param>
  /// <param name="id">Model ID.</param>
  protected Task PublishAsync(ModelEventAction action, TKey id)
  {
    return this.eventPublisher.PublishAsync(async ct => {
      TModel? model = await this.GetByIdAsync(id, this.EventInclusions, ct);

      return model == null ? null : new ModelEvent<TModel>(action, model) { AffectsContent = this.AffectsContent(action) };
    });
  }
}

/// <summary>
/// Service that publishes the events of the model changes, for the models with two keys (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
/// <typeparam name="TKey1">First primary key type.</typeparam>
/// <typeparam name="TKey2">Second primary key type.</typeparam>
/// <typeparam name="TEntity">Entity type.</typeparam>
/// <typeparam name="TModel">Model type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public class EventPublishingService<TKey1, TKey2, TEntity, TModel, TFilter> : Service<TKey1, TKey2, TEntity, TModel, TFilter>
  where TEntity : class, IEntity, new()
  where TModel : class, IModel<TEntity>
  where TFilter : class, IFilter
{
  /// <summary>
  /// Publisher of the events.
  /// </summary>
  protected readonly IEventPublisher eventPublisher;

  /// <summary>
  /// Related models the models of the events are loaded with (e.g. the localizations), none by default.
  /// </summary>
  protected virtual IEnumerable<IInclusion<TModel>>? EventInclusions => null;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public EventPublishingService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<TEntity, TFilter>>? queryPrefilters = null, IValidator<TModel>? validator = null) : base(dbContext, queryPrefilters, validator)
  {
    this.eventPublisher = eventPublisher;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the created model.
  /// </remarks>
  public override async Task<TModel> CreateAsync(TModel model, CancellationToken cancellationToken = default)
  {
    TModel createdModel = await base.CreateAsync(model, cancellationToken);
    object?[] keyValues = this.GetKeyValues(createdModel);

    await this.PublishAsync(ModelEventAction.Created, (TKey1)keyValues[0]!, (TKey2)keyValues[1]!);
    return createdModel;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the model loaded again, so it has the saved values rather than the given ones (that can
  /// be partial).
  /// </remarks>
  public override async Task EditAsync(TModel model, CancellationToken cancellationToken = default)
  {
    await base.EditAsync(model, cancellationToken);

    object?[] keyValues = this.GetKeyValues(model);

    await this.PublishAsync(ModelEventAction.Edited, (TKey1)keyValues[0]!, (TKey2)keyValues[1]!);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Publishes the event with the model as it was before the deletion.
  /// </remarks>
  public override async Task DeleteAsync(TKey1 id1, TKey2 id2, CancellationToken cancellationToken = default)
  {
    TModel? model = await this.GetByIdAsync(id1, id2, this.EventInclusions, cancellationToken);

    await base.DeleteAsync(id1, id2, cancellationToken);

    if (model != null)
      await this.eventPublisher.PublishAsync(new ModelEvent<TModel>(ModelEventAction.Deleted, model) { AffectsContent = this.AffectsContent(ModelEventAction.Deleted) });
  }

  /// <summary>
  /// Returns whether the change of the model changes the content (see <see cref="IEvent.AffectsContent"/>), so the
  /// caches of it are cleared. Always by default.
  /// </summary>
  /// <param name="action">What happened to the model.</param>
  /// <returns><c>true</c> if the change of the model changes the content.</returns>
  protected virtual bool AffectsContent(ModelEventAction action) => true;

  /// <summary>
  /// Publishes the event of the created or edited model, loaded after the changes are saved.
  /// </summary>
  /// <param name="action">Created or edited.</param>
  /// <param name="id1">First key of the model.</param>
  /// <param name="id2">Second key of the model.</param>
  protected Task PublishAsync(ModelEventAction action, TKey1 id1, TKey2 id2)
  {
    return this.eventPublisher.PublishAsync(async ct => {
      TModel? model = await this.GetByIdAsync(id1, id2, this.EventInclusions, ct);

      return model == null ? null : new ModelEvent<TModel>(action, model) { AffectsContent = this.AffectsContent(action) };
    });
  }
}
