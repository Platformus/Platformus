// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Webhooks;

namespace Platformus.Core.Api.Events;

/// <summary>
/// Webhooks the events are sent to, added by <see cref="Extensions.EventsBuilderExtensions.AddWebhook"/>.
/// </summary>
public class EventWebhookOptions
{
  /// <summary>
  /// Webhooks, each of them gets all the events.
  /// </summary>
  public List<Webhook> Webhooks { get; } = [];
}
