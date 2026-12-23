// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Requests sent to the webhooks, and the status codes they are answered with.
/// </summary>
public class WebhookLog
{
  private readonly ConcurrentQueue<WebhookRequest> requests = new ConcurrentQueue<WebhookRequest>();
  private readonly ConcurrentQueue<int> statusCodes = new ConcurrentQueue<int>();

  /// <summary>
  /// Received requests in the order they were received.
  /// </summary>
  public IReadOnlyList<WebhookRequest> All => [.. this.requests];

  /// <summary>
  /// Sets the status codes of the next responses (200 when they are over).
  /// </summary>
  public void RespondWith(params int[] codes)
  {
    foreach (int code in codes)
      this.statusCodes.Enqueue(code);
  }

  /// <summary>
  /// Records a request and returns the status code to respond with.
  /// </summary>
  public int Add(WebhookRequest request)
  {
    this.requests.Enqueue(request);
    return this.statusCodes.TryDequeue(out int code) ? code : 200;
  }

  /// <summary>
  /// Waits until there are at least the given number of requests, or the timeout passes.
  /// </summary>
  public async Task<IReadOnlyList<WebhookRequest>> WaitForAsync(int count, TimeSpan timeout)
  {
    DateTime deadline = DateTime.UtcNow + timeout;

    while (this.requests.Count < count && DateTime.UtcNow < deadline)
      await Task.Delay(50);

    return this.All;
  }
}
