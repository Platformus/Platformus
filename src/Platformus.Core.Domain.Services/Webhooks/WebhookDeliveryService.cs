// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Platformus.Core.Domain.Services.Webhooks;

// Sends the requests of the WebhookQueue in the background, each one independently of the others. A failed request (an
// error or a timeout) is repeated after the delays of WebhookOptions, then it's logged and dropped.
internal sealed class WebhookDeliveryService : BackgroundService
{
  /// <summary>
  /// Name of the HTTP client of the webhooks.
  /// </summary>
  public const string HttpClientName = "Platformus.Webhooks";

  private static readonly int[] DefaultRetryDelays = [10, 60, 600];

  private readonly WebhookQueue queue;
  private readonly IHttpClientFactory httpClientFactory;
  private readonly ILogger<WebhookDeliveryService> logger;
  private readonly TimeSpan[] retryDelays;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public WebhookDeliveryService(WebhookQueue queue, IHttpClientFactory httpClientFactory, IOptions<WebhookOptions> options, ILogger<WebhookDeliveryService> logger)
  {
    this.queue = queue;
    this.httpClientFactory = httpClientFactory;
    this.logger = logger;
    this.retryDelays = (options.Value.RetryDelays ?? DefaultRetryDelays).Select(d => TimeSpan.FromSeconds(d)).ToArray();
  }

  /// <inheritdoc/>
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    await foreach (WebhookRequest request in this.queue.Reader.ReadAllAsync(stoppingToken))
      _ = this.DeliverAsync(request, stoppingToken);
  }

  private async Task DeliverAsync(WebhookRequest request, CancellationToken stoppingToken)
  {
    for (int attempt = 0; ; attempt++)
    {
      string? error;

      try
      {
        using HttpRequestMessage message = CreateMessage(request);
        using HttpResponseMessage response = await this.httpClientFactory.CreateClient(HttpClientName).SendAsync(message, stoppingToken);

        if (response.IsSuccessStatusCode) return;

        error = $"status {(int)response.StatusCode}";
      }

      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        return;
      }

      catch (Exception e)
      {
        error = e.Message;
      }

      if (attempt == this.retryDelays.Length)
      {
        this.logger.LogError("The request wasn't sent to {Url}: {Error}.", request.Webhook.Url, error);
        return;
      }

      this.logger.LogWarning("The request wasn't sent to {Url}: {Error}. It will be sent again in {Delay}.", request.Webhook.Url, error, this.retryDelays[attempt]);

      try
      {
        await Task.Delay(this.retryDelays[attempt], stoppingToken);
      }

      catch (OperationCanceledException)
      {
        return;
      }
    }
  }

  private static HttpRequestMessage CreateMessage(WebhookRequest request)
  {
    HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, request.Webhook.Url) {
      Content = new StringContent(request.Body, Encoding.UTF8, "application/json")
    };

    foreach (KeyValuePair<string, string> header in request.Headers)
      message.Headers.Add(header.Key, header.Value);

    if (!string.IsNullOrEmpty(request.Webhook.Secret))
    {
      byte[] signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(request.Webhook.Secret), Encoding.UTF8.GetBytes(request.Body));

      message.Headers.Add("X-Platformus-Signature", $"sha256={Convert.ToHexStringLower(signature)}");
    }

    return message;
  }
}
