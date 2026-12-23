// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Events handled by the recording handler.
/// </summary>
public class EventLog
{
  private readonly ConcurrentQueue<IEvent> events = new ConcurrentQueue<IEvent>();

  /// <summary>
  /// Whether the throwing handler throws (see <see cref="ThrowingEventHandler"/>).
  /// </summary>
  public bool IsThrowing { get; set; }

  /// <summary>
  /// Handled events in the order they were handled.
  /// </summary>
  public IReadOnlyList<IEvent> All => [.. this.events];

  /// <summary>
  /// Names of the handled events.
  /// </summary>
  public IReadOnlyList<string> Names => this.All.Select(e => e.Name).ToList();

  /// <summary>
  /// Adds an event.
  /// </summary>
  public void Add(IEvent @event)
  {
    this.events.Enqueue(@event);
  }

  /// <summary>
  /// Removes the recorded events.
  /// </summary>
  public void Clear()
  {
    this.events.Clear();
  }
}
