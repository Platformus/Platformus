// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.OutputCaching;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Website.Caching;

/// <summary>
/// Evicts the cached pages on the events that change the content (see <see cref="IEvent.AffectsContent"/>, e.g.
/// "Object.Edited"), so the changes made by the API and the code are seen at once. It's the only way the pages are
/// evicted, so the models shown on them must be changed by the services that publish the events (see
/// <c>EventPublishingService</c>). The other events (e.g. a submitted form or a created file) are skipped.
/// </summary>
public class WebsiteCacheEventHandler : IEventHandler
{
  private readonly IOutputCacheStore outputCacheStore;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public WebsiteCacheEventHandler(IOutputCacheStore outputCacheStore)
  {
    this.outputCacheStore = outputCacheStore;
  }

  /// <inheritdoc/>
  public async Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (!@event.AffectsContent) return;

    await this.outputCacheStore.EvictByTagAsync(WebsiteOutputCachePolicy.Tag, cancellationToken);
  }
}
