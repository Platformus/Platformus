// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Event handler that records the events.
/// </summary>
public class RecordingEventHandler : IEventHandler
{
  private readonly EventLog log;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public RecordingEventHandler(EventLog log)
  {
    this.log = log;
  }

  /// <inheritdoc/>
  public Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    this.log.Add(@event);
    return Task.CompletedTask;
  }
}
