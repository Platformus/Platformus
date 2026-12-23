// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Event handler that throws if <see cref="EventLog.IsThrowing"/> is set (the other handlers must still work).
/// </summary>
public class ThrowingEventHandler : IEventHandler
{
  private readonly EventLog log;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ThrowingEventHandler(EventLog log)
  {
    this.log = log;
  }

  /// <inheritdoc/>
  public Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (this.log.IsThrowing)
      throw new InvalidOperationException("The test handler fails.");

    return Task.CompletedTask;
  }
}
