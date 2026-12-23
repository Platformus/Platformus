// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Sent email.
/// </summary>
public record SentEmail(string Recipient, string Subject, string Body, IReadOnlyList<SentEmailAttachment> Attachments)
{
  /// <summary>
  /// Returns the token of the link in the email (e.g. "...?token=..."), or null if there is no such link.
  /// </summary>
  public string? GetToken()
  {
    Match match = Regex.Match(this.Body, "token=([^\"&<\\s]+)");

    return match.Success ? Uri.UnescapeDataString(match.Groups[1].Value) : null;
  }
}
