// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.Webhooks;

/// <summary>
/// Posts the requests to the webhooks in the background, so a slow webhook doesn't slow the requests down.
/// A failed request (an error or a timeout) is repeated a few times with growing delays, then it's logged and dropped.
/// The requests wait in memory, so the ones that aren't sent yet are lost when the server stops.
/// </summary>
public interface IWebhookSender
{
  /// <summary>
  /// Adds a request to the queue. If the webhook has a secret, the request is signed: the "X-Platformus-Signature"
  /// header is "sha256=" and the hex HMAC-SHA256 of the body.
  /// </summary>
  /// <param name="webhook">Webhook.</param>
  /// <param name="body">Request body (JSON).</param>
  /// <param name="headers">Other headers of the request (e.g. the event name), or <c>null</c>.</param>
  void Send(Webhook webhook, string body, IReadOnlyDictionary<string, string>? headers = null);
}
