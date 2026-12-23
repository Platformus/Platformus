// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Webhooks;

namespace Platformus.Core.Domain.Services.Webhooks;

// Adds the requests to the WebhookQueue, the WebhookDeliveryService sends them.
internal sealed class WebhookSender : IWebhookSender
{
  private readonly WebhookQueue queue;

  /// <summary>
  /// Creates the sender.
  /// </summary>
  public WebhookSender(WebhookQueue queue)
  {
    this.queue = queue;
  }

  /// <inheritdoc/>
  public void Send(Webhook webhook, string body, IReadOnlyDictionary<string, string>? headers = null)
  {
    this.queue.Enqueue(new WebhookRequest(webhook, body, headers ?? new Dictionary<string, string>()));
  }
}
