// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Core.Domain.Services.Abstractions.Events;

/// <summary>
/// Event of a model change (see <see cref="ModelEvent{TModel}"/>). It's covariant, so the events of any models can be
/// handled together (e.g. <c>@event is IModelEvent&lt;IModel&gt; modelEvent</c>).
/// </summary>
/// <typeparam name="TModel">Model type.</typeparam>
public interface IModelEvent<out TModel> : IEvent where TModel : class, IModel

{
  /// <summary>
  /// What happened to the model.
  /// </summary>
  ModelEventAction Action { get; }

  /// <summary>
  /// Model: the created or edited one as it's saved, the deleted one as it was before the deletion.
  /// </summary>
  TModel Model { get; }
}
