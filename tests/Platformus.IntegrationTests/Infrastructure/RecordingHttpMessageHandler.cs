// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// HTTP handler of the webhook client that records the requests instead of sending them.
/// </summary>
public class RecordingHttpMessageHandler : HttpMessageHandler
{
  private readonly WebhookLog log;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public RecordingHttpMessageHandler(WebhookLog log)
  {
    this.log = log;
  }

  /// <inheritdoc/>
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    string body = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
    Dictionary<string, string> headers = request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase);
    int code = this.log.Add(new WebhookRequest(request.RequestUri!, headers, body));

    return new HttpResponseMessage((System.Net.HttpStatusCode)code);
  }
}
