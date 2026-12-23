// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Webhooks;

namespace Platformus.Core.Domain.Services.Webhooks;

/// <summary>
/// Request to a webhook, waiting in the <see cref="WebhookQueue"/>.
/// </summary>
/// <param name="Webhook">Webhook.</param>
/// <param name="Body">Request body (JSON).</param>
/// <param name="Headers">Other headers of the request.</param>
internal sealed record WebhookRequest(Webhook Webhook, string Body, IReadOnlyDictionary<string, string> Headers);
