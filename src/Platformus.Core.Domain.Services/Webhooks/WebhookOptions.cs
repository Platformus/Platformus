// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Webhooks;

/// <summary>
/// Delivery of the webhook requests, the "Webhooks" configuration section.
/// </summary>
public class WebhookOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "Webhooks";

  /// <summary>
  /// Delays in seconds before the repeated attempts to send a failed request, one attempt per delay (10 seconds,
  /// 1 minute, and 10 minutes by default). The request is dropped after the last one fails, an empty list disables the
  /// repeated attempts.
  /// </summary>
  public int[]? RetryDelays { get; set; }
}
