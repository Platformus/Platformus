// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// File attached to a sent email, with the copied content.
/// </summary>
public record SentEmailAttachment(string Filename, string ContentType, byte[] Content);
