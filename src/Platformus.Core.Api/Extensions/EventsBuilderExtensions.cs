// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Core.Api.Events;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Abstractions.Webhooks;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Core.Api.Extensions;

/// <summary>
/// Event handlers of the API.
/// </summary>
public static class EventsBuilderExtensions
{
  /// <summary>
  /// Adds a webhook all the events are posted to (see <see cref="WebhookEventHandler"/>). It can be called several
  /// times, for several URLs.
  /// </summary>
  /// <param name="events">Events builder.</param>
  /// <param name="url">URL the events are posted to.</param>
  /// <param name="secret">Key of the signature of the request body, or <c>null</c> if the requests aren't signed.</param>
  /// <returns>Builder.</returns>
  public static EventsBuilder AddWebhook(this EventsBuilder events, string url, string? secret = null)
  {
    events.Services.Configure<EventWebhookOptions>(options => options.Webhooks.Add(new Webhook(url, secret)));

    // A single handler sends the events to all the webhooks.
    events.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventHandler, WebhookEventHandler>());
    return events;
  }
}
