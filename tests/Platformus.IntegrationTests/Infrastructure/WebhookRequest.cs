// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Request sent to a webhook.
/// </summary>
public record WebhookRequest(Uri Url, IReadOnlyDictionary<string, string> Headers, string Body);
