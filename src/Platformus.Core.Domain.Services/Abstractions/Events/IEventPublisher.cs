// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.Events;

/// <summary>
/// Publishes the events to all the event handlers.
/// </summary>
public interface IEventPublisher
{
  /// <summary>
  /// Publishes an event: passes it to the handlers in the order they are added. If it's published in a transaction,
  /// it's passed after the transaction is committed, and discarded if it fails. The transaction must be started
  /// by <c>InTransactionAsync</c>, otherwise its commit can't be seen.
  /// The changes are saved already, so the event isn't canceled with the request (e.g. if the client disconnects right
  /// after the changes), the handlers get the token of the application stopping.
  /// </summary>
  /// <exception cref="InvalidOperationException">The current transaction isn't started by <c>InTransactionAsync</c>.</exception>
  /// <param name="event">Event.</param>
  Task PublishAsync(IEvent @event);

  /// <summary>
  /// Publishes an event created when it's passed to the handlers, so after the transaction, if there is one (e.g. with
  /// the model loaded after all its changes are saved). An error of the creation is logged, the event isn't published then.
  /// </summary>
  /// <exception cref="InvalidOperationException">The current transaction isn't started by <c>InTransactionAsync</c>.</exception>
  /// <param name="createEvent">
  /// Creates the event, or returns <c>null</c> if there is nothing to publish (e.g. the model doesn't exist). It gets
  /// the token of the application stopping, as the handlers do.
  /// </param>
  Task PublishAsync(Func<CancellationToken, Task<IEvent?>> createEvent);
}
