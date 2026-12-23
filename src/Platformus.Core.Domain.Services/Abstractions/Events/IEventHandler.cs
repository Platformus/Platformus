// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.Events;

/// <summary>
/// Handles all the published events, checking their types itself (e.g. <c>@event is ModelEvent&lt;Object&gt; objectEvent</c>).
/// It's added by <see cref="Services.Events.EventsBuilder.AddHandler{THandler}"/>.
/// </summary>
public interface IEventHandler
{
  /// <summary>
  /// Handles an event. It's called after the changes are saved, in the scope of the request that made them.
  /// An exception is logged and doesn't affect the request or the other handlers.
  /// </summary>
  /// <param name="event">Event.</param>
  /// <param name="cancellationToken">
  /// Token of the application stopping (not of the request, as the changes are saved already).
  /// </param>
  Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default);
}
