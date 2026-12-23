// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.Webhooks;

/// <summary>
/// Address the requests are posted to by the <see cref="IWebhookSender"/>.
/// </summary>
public class Webhook
{
  /// <summary>
  /// URL the requests are posted to.
  /// </summary>
  public string Url { get; }

  /// <summary>
  /// Key of the signature of the request body (the "X-Platformus-Signature" header), or <c>null</c> if the requests
  /// aren't signed.
  /// </summary>
  public string? Secret { get; }

  /// <summary>
  /// Creates a webhook.
  /// </summary>
  /// <param name="url">URL the requests are posted to.</param>
  /// <param name="secret">Key of the signature, or <c>null</c> if the requests aren't signed.</param>
  public Webhook(string url, string? secret = null)
  {
    this.Url = url;
    this.Secret = secret;
  }
}
