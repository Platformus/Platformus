// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Sends emails.
/// </summary>
public interface IEmailSender
{
  /// <summary>
  /// Sends an email.
  /// </summary>
  /// <param name="recipientEmail">Recipient email address.</param>
  /// <param name="subject">Subject.</param>
  /// <param name="body">Body.</param>
  /// <param name="isBodyHtml">Whether the body is HTML rather than plain text.</param>
  /// <param name="attachments">Attached files, or <c>null</c> if there are none.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task SendAsync(string recipientEmail, string subject, string body, bool isBodyHtml = true, IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default);
}
