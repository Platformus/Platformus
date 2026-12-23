// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Channels;

namespace Platformus.Core.Domain.Services.Webhooks;

// Requests to the webhooks added by the WebhookSender and sent by the WebhookDeliveryService. It's in memory, so the
// requests that aren't sent yet are lost when the server stops.
internal sealed class WebhookQueue
{
  private readonly Channel<WebhookRequest> channel = Channel.CreateUnbounded<WebhookRequest>();

  /// <summary>
  /// Reads the requests.
  /// </summary>
  public ChannelReader<WebhookRequest> Reader => this.channel.Reader;

  /// <summary>
  /// Adds a request to the queue.
  /// </summary>
  /// <param name="request">Request.</param>
  public void Enqueue(WebhookRequest request)
  {
    this.channel.Writer.TryWrite(request);
  }
}
