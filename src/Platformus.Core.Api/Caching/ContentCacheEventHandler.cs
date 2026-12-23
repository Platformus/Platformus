// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Api.Caching;

/// <summary>
/// Clears the content cache on the events that change the content (see <see cref="IEvent.AffectsContent"/>, e.g.
/// "Object.Edited"), so the changes made by the API and the code (e.g. a seeder) are seen at once. It's the only way
/// the cache is cleared, so the models of the cached content must be changed by the services that publish the events
/// (see <c>EventPublishingService</c>). The other events (e.g. a submitted form or a created file) are skipped.
/// </summary>
public class ContentCacheEventHandler : IEventHandler
{
  private readonly ContentCache cache;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ContentCacheEventHandler(ContentCache cache)
  {
    this.cache = cache;
  }

  /// <inheritdoc/>
  public Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (@event.AffectsContent)
      this.cache.Clear();

    return Task.CompletedTask;
  }
}
