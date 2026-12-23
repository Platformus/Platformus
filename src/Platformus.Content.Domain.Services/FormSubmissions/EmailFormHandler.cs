// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Sends the submissions to the email addresses (see <see cref="RecipientsParameter"/>): the subject is the name of the
/// form, the body has the names of the fields (in the current culture) with their values, and the files are attached.
/// </summary>
public class EmailFormHandler : IFormHandler
{
  /// <summary>
  /// Code of the parameter with the email addresses, separated by commas.
  /// </summary>
  public const string RecipientsParameter = "recipients";

  private readonly IEmailSender emailSender;

  /// <inheritdoc/>
  public string Name => "FormHandlers.Email";

  /// <inheritdoc/>
  public IEnumerable<FormHandlerParameter> Parameters => [
    new FormHandlerParameter(RecipientsParameter, "FormHandlerParameters.Recipients", FormHandlerParameterEditors.TextBox)
  ];

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public EmailFormHandler(IEmailSender emailSender)
  {
    this.emailSender = emailSender;
  }

  /// <inheritdoc/>
  public IEnumerable<string> GetParameterErrors(string? parameters)
  {
    string[] recipients = GetRecipients(parameters);

    if (recipients.Length == 0 || !recipients.All(r => MailAddress.TryCreate(r, out MailAddress? address) && address.Address == r))
      yield return "The email addresses are required, separated by commas.";
  }

  /// <inheritdoc/>
  public async Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default)
  {
    string body = GetBody(submission);

    // Each email gets its own streams of the files, as the sender reads and disposes them.
    foreach (string recipient in GetRecipients(parameters))
    {
      List<EmailAttachment> attachments = [.. submission.Files.Values.Select(f => new EmailAttachment(f.Filename, f.ContentType, f.OpenReadStream()))];

      await this.emailSender.SendAsync(recipient, submission.Form.Name!, body, isBodyHtml: true, attachments, cancellationToken);
    }
  }

  // The addresses can be separated by commas, semicolons, or spaces.
  private static string[] GetRecipients(string? parameters)
  {
    return (JsonParameters.GetString(parameters, RecipientsParameter) ?? string.Empty).Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
  }

  // The fields go in their order, the empty ones are skipped.
  private static string GetBody(FormSubmission submission)
  {
    StringBuilder body = new StringBuilder();

    foreach (Field field in (submission.Form.Fields ?? []).OrderBy(f => f.Position))
    {
      string? value = submission.Values.GetValueOrDefault(field.Code!) ?? submission.Files.GetValueOrDefault(field.Code!)?.Filename;

      if (value == null) continue;

      body.Append(CultureInfo.InvariantCulture, $"<p><b>{WebUtility.HtmlEncode(GetName(field))}</b><br />{WebUtility.HtmlEncode(value).ReplaceLineEndings("<br />")}</p>");
    }

    return body.ToString();
  }

  // The name in the current culture, or in any other one, or the code if there is none.
  private static string GetName(Field field)
  {
    string cultureId = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
    LocalizedField? localizedField = field.LocalizedFields?.FirstOrDefault(lf => lf.Culture?.Id == cultureId) ?? field.LocalizedFields?.FirstOrDefault();

    return string.IsNullOrEmpty(localizedField?.Name) ? field.Code! : localizedField.Name;
  }
}
