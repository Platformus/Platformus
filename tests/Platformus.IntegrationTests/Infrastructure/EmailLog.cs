// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Email sender that records the emails instead of sending them.
/// </summary>
public class EmailLog : IEmailSender
{
  private readonly ConcurrentQueue<SentEmail> emails = new ConcurrentQueue<SentEmail>();

  /// <summary>
  /// Sent emails in the order they were sent.
  /// </summary>
  public IReadOnlyList<SentEmail> All => [.. this.emails];

  /// <inheritdoc/>
  public Task SendAsync(string recipientEmail, string subject, string body, bool isBodyHtml = true, IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default)
  {
    // The content of the attachments is copied and the streams are disposed, as the SMTP sender does.
    List<SentEmailAttachment> sentAttachments = [];

    foreach (EmailAttachment attachment in attachments ?? [])
    {
      using (attachment.Content)
      using (MemoryStream content = new MemoryStream())
      {
        attachment.Content.CopyTo(content);
        sentAttachments.Add(new SentEmailAttachment(attachment.Filename, attachment.ContentType, content.ToArray()));
      }
    }

    this.emails.Enqueue(new SentEmail(recipientEmail, subject, body, sentAttachments));
    return Task.CompletedTask;
  }

  /// <summary>
  /// Returns the emails sent to the recipient.
  /// </summary>
  public IReadOnlyList<SentEmail> To(string recipient)
  {
    return this.All.Where(e => string.Equals(e.Recipient, recipient, StringComparison.OrdinalIgnoreCase)).ToList();
  }

  /// <summary>
  /// Waits for an email sent to the recipient, as some emails are sent in the background (e.g. the password reset
  /// link).
  /// </summary>
  /// <param name="recipient">Recipient email address.</param>
  /// <param name="predicate">Condition the email must meet, or <c>null</c> for any email.</param>
  /// <returns>The last email that meets the condition.</returns>
  /// <exception cref="TimeoutException">There is no such email in 10 seconds.</exception>
  public async Task<SentEmail> WaitForAsync(string recipient, Func<SentEmail, bool>? predicate = null)
  {
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);

    while (true)
    {
      SentEmail? email = this.To(recipient).LastOrDefault(predicate ?? (_ => true));

      if (email != null)
        return email;

      if (DateTime.UtcNow > deadline)
        throw new TimeoutException($"There is no email to {recipient}.");

      await Task.Delay(10);
    }
  }
}
