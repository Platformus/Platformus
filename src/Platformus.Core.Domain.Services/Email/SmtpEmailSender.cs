// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Domain.Services.Email;

/// <summary>
/// Sends emails via SMTP using <see cref="SmtpOptions"/>.
/// The options are read on each send, so configuration changes apply without a restart.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
  private readonly IOptionsMonitor<SmtpOptions> smtpOptions;

  /// <summary>
  /// Creates the sender.
  /// </summary>
  public SmtpEmailSender(IOptionsMonitor<SmtpOptions> smtpOptions)
  {
    this.smtpOptions = smtpOptions;
  }

  /// <inheritdoc/>
  public async Task SendAsync(string recipientEmail, string subject, string body, bool isBodyHtml = true, IEnumerable<EmailAttachment>? attachments = null, CancellationToken cancellationToken = default)
  {
    SmtpOptions options = this.smtpOptions.CurrentValue;

    Validate(options);

    using MailMessage message = new MailMessage(new MailAddress(options.SenderEmail!, options.SenderName), new MailAddress(recipientEmail)) {
      Subject = subject,
      Body = body,
      IsBodyHtml = isBodyHtml
    };

    // The streams of the attachments are disposed with the message.
    foreach (EmailAttachment attachment in attachments ?? [])
      message.Attachments.Add(new Attachment(attachment.Content, attachment.Filename, attachment.ContentType));

    using SmtpClient smtpClient = new SmtpClient(options.Host, options.Port) { EnableSsl = options.UseSsl };

    if (!string.IsNullOrEmpty(options.Username))
      smtpClient.Credentials = new NetworkCredential(options.Username, options.Password);

    await smtpClient.SendMailAsync(message, cancellationToken);
  }

  // Tells all the invalid values at once (e.g. the missing host and sender email of the SMTP that isn't set up).
  private static void Validate(SmtpOptions options)
  {
    List<ValidationResult> results = [];

    if (!Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true))
      throw new InvalidOperationException($"The \"{SmtpOptions.SectionName}\" configuration is invalid: {string.Join(" ", results.Select(r => r.ErrorMessage))}");
  }
}
