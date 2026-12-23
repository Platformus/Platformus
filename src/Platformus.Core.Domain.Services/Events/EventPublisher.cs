// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Domain.Services.Events;

/// <summary>
/// Passes the events to the handlers after the changes are saved (see
/// <see cref="DbContextExtensions.AfterCommitAsync"/>).
/// A failed handler is logged, so it doesn't affect the request or the other handlers. The events are handled with the
/// token of the application stopping, so they aren't canceled with the request that saved the changes.
/// </summary>
/// <remarks>
/// The handlers are resolved when an event is handled, as they can depend on the services that publish the events
/// (e.g. a webhook loads the objects with the object service).
/// </remarks>
public class EventPublisher : IEventPublisher
{
  private readonly DbContext dbContext;
  private readonly IServiceProvider serviceProvider;
  private readonly IHostApplicationLifetime applicationLifetime;
  private readonly ILogger<EventPublisher> logger;

  /// <summary>
  /// Creates the publisher.
  /// </summary>
  public EventPublisher(DbContext dbContext, IServiceProvider serviceProvider, IHostApplicationLifetime applicationLifetime, ILogger<EventPublisher> logger)
  {
    this.dbContext = dbContext;
    this.serviceProvider = serviceProvider;
    this.applicationLifetime = applicationLifetime;
    this.logger = logger;
  }

  /// <inheritdoc/>
  public Task PublishAsync(IEvent @event)
  {
    return this.PublishAsync(_ => Task.FromResult<IEvent?>(@event));
  }

  /// <inheritdoc/>
  public Task PublishAsync(Func<CancellationToken, Task<IEvent?>> createEvent)
  {
    return this.dbContext.AfterCommitAsync(() => this.HandleAsync(createEvent, this.applicationLifetime.ApplicationStopping));
  }

  // Never throws, as the changes are already saved.
  private async Task HandleAsync(Func<CancellationToken, Task<IEvent?>> createEvent, CancellationToken cancellationToken)
  {
    IEvent? @event = null;

    try
    {
      @event = await createEvent(cancellationToken);

      if (@event == null) return;

      foreach (IEventHandler eventHandler in this.serviceProvider.GetServices<IEventHandler>())
      {
        try
        {
          await eventHandler.HandleAsync(@event, cancellationToken);
        }

        catch (Exception e)
        {
          this.logger.LogError(e, "The {HandlerName} event handler failed to handle the {EventName} event.", eventHandler.GetType().Name, @event.Name);
        }
      }
    }

    catch (Exception e)
    {
      this.logger.LogError(e, "The {EventName} event wasn't handled.", @event?.Name ?? "new");
    }
  }
}
