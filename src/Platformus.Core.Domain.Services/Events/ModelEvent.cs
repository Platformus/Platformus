// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Domain.Services.Events;

/// <summary>
/// Event of a model change (e.g. a created form). The name is the model type name with the action (e.g. "Form.Created").
/// The handlers get the model, and the webhooks get its DTO, as the API clients do.
/// </summary>
/// <typeparam name="TModel">Model type.</typeparam>
public class ModelEvent<TModel> : IModelEvent<TModel> where TModel : class, IModel
{
  /// <inheritdoc/>
  public string Name => $"{typeof(TModel).Name}.{this.Action}";

  /// <inheritdoc/>
  /// <remarks>
  /// The service that publishes the event sets it (see <c>EventPublishingService.AffectsContent</c>).
  /// </remarks>
  public bool AffectsContent { get; init; } = true;

  /// <inheritdoc/>
  public ModelEventAction Action { get; }

  /// <inheritdoc/>
  public TModel Model { get; }

  /// <summary>
  /// Creates an event.
  /// </summary>
  /// <param name="action">What happened to the model.</param>
  /// <param name="model">Model.</param>
  public ModelEvent(ModelEventAction action, TModel model)
  {
    this.Action = action;
    this.Model = model;
  }
}

/// <summary>
/// Creates the model events without specifying the model type.
/// </summary>
public static class ModelEvent
{
  /// <summary>
  /// Creates the event of a created model.
  /// </summary>
  public static ModelEvent<TModel> Created<TModel>(TModel model) where TModel : class, IModel => new(ModelEventAction.Created, model);

  /// <summary>
  /// Creates the event of an edited model.
  /// </summary>
  public static ModelEvent<TModel> Edited<TModel>(TModel model) where TModel : class, IModel => new(ModelEventAction.Edited, model);

  /// <summary>
  /// Creates the event of a deleted model.
  /// </summary>
  public static ModelEvent<TModel> Deleted<TModel>(TModel model) where TModel : class, IModel => new(ModelEventAction.Deleted, model);
}
