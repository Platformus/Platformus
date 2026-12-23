// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net;
using System.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.Core.Api.Emails;

/// <summary>
/// Sends the account emails: the password reset link, the password change notification, the new email confirmation
/// link, and the email change notification.
/// The texts are in Resources/Emails.resx, in the language of the request (its Accept-Language header).
/// The links lead to the admin panel at <see cref="AccountOptions.Url"/>.
/// A failed email is logged instead of failing the request, as the SMTP server may be not configured yet.
/// </summary>
public class AccountEmailSender
{
  private static readonly ResourceManager ResourceManager = new ResourceManager("Platformus.Core.Api.Resources.Emails", typeof(AccountEmailSender).Assembly);

  private readonly IEmailSender emailSender;
  private readonly IServiceScopeFactory serviceScopeFactory;
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly AccountOptions options;
  private readonly ILogger<AccountEmailSender> logger;
  private readonly TimeProvider timeProvider;

  /// <summary>
  /// Creates the sender.
  /// </summary>
  public AccountEmailSender(IEmailSender emailSender, IServiceScopeFactory serviceScopeFactory, IHttpContextAccessor httpContextAccessor, IOptions<AccountOptions> options, ILogger<AccountEmailSender> logger, TimeProvider timeProvider)
  {
    this.emailSender = emailSender;
    this.serviceScopeFactory = serviceScopeFactory;
    this.httpContextAccessor = httpContextAccessor;
    this.options = options.Value;
    this.logger = logger;
    this.timeProvider = timeProvider;
  }

  /// <summary>
  /// Sends the link to set a new password in the background, as it's sent only to a registered email, and the response
  /// time mustn't reveal it.
  /// </summary>
  /// <param name="credential">Email and password credential with its user.</param>
  /// <param name="token">Password reset token.</param>
  public void SendPasswordReset(Credential credential, string token)
  {
    string url = $"{this.GetAdminUrl()}/set-password?token={Uri.EscapeDataString(token)}";
    (string subject, string body) = this.Compose(credential, "PasswordReset", Html(url), this.options.PasswordResetExpires);
    IServiceScopeFactory serviceScopeFactory = this.serviceScopeFactory;
    ILogger<AccountEmailSender> logger = this.logger;

    // The request ends before the email is sent, so the email sender (scoped) is taken from a scope of its own.
    _ = Task.Run(async () => {
      using IServiceScope scope = serviceScopeFactory.CreateScope();

      await DeliverAsync(scope.ServiceProvider.GetRequiredService<IEmailSender>(), logger, credential.Identifier!, subject, body, "PasswordReset", credential.User?.Id, CancellationToken.None);
    });
  }

  /// <summary>
  /// Notifies that the password has been changed, with the link to reset it if it wasn't the user.
  /// </summary>
  /// <param name="credential">Email and password credential with its user.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task SendPasswordChangedAsync(Credential credential, CancellationToken cancellationToken = default)
  {
    string url = $"{this.GetAdminUrl()}/reset-password";

    await this.SendAsync(credential.Identifier!, credential, "PasswordChanged", cancellationToken, this.Now(), Html(url));
  }

  /// <summary>
  /// Sends the link to confirm the new email to it.
  /// </summary>
  /// <param name="credential">Email and password credential with its user.</param>
  /// <param name="email">New email.</param>
  /// <param name="token">Email change token.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task SendEmailChangeAsync(Credential credential, string email, string token, CancellationToken cancellationToken = default)
  {
    string url = $"{this.GetAdminUrl()}/profile/email/confirm?token={Uri.EscapeDataString(token)}";

    await this.SendAsync(email, credential, "EmailChange", cancellationToken, Html(email), Html(url), this.options.EmailChangeExpires);
  }

  /// <summary>
  /// Notifies the old email that the email has been changed.
  /// </summary>
  /// <param name="credential">Email and password credential with its user.</param>
  /// <param name="oldEmail">Old email the notification is sent to.</param>
  /// <param name="email">New email.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task SendEmailChangedAsync(Credential credential, string oldEmail, string email, CancellationToken cancellationToken = default)
  {
    await this.SendAsync(oldEmail, credential, "EmailChanged", cancellationToken, Html(email), this.Now());
  }

  // Composes (see Compose) and sends the email.
  private async Task SendAsync(string recipientEmail, Credential credential, string name, CancellationToken cancellationToken, params object[] arguments)
  {
    (string subject, string body) = this.Compose(credential, name, arguments);

    await DeliverAsync(this.emailSender, this.logger, recipientEmail, subject, body, name, credential.User?.Id, cancellationToken);
  }

  // Returns the "{name}.Subject" subject and the "{name}.Body" body. The first body argument is the user name.
  private (string Subject, string Body) Compose(Credential credential, string name, params object[] arguments)
  {
    CultureInfo culture = this.GetCulture();
    string subject = ResourceManager.GetString($"{name}.Subject", culture)!;
    object?[] bodyArguments = new object?[] { Html(credential.User?.Name) }.Concat(arguments).ToArray();

    return (subject, string.Format(culture, ResourceManager.GetString($"{name}.Body", culture)!, bodyArguments));
  }

  private string GetAdminUrl()
  {
    return this.options.Url.TrimEnd('/');
  }

  // The most preferred language of the request. The resources fall back to English if there are no texts in it.
  private CultureInfo GetCulture()
  {
    StringWithQualityHeaderValue? language = this.httpContextAccessor.HttpContext?.Request.GetTypedHeaders().AcceptLanguage
      .OrderByDescending(l => l.Quality ?? 1)
      .FirstOrDefault();

    try
    {
      return language == null ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(language.Value.Value!);
    }

    catch (CultureNotFoundException)
    {
      return CultureInfo.InvariantCulture;
    }
  }

  private string Now()
  {
    return this.timeProvider.GetUtcNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
  }

  private static async Task DeliverAsync(IEmailSender emailSender, ILogger logger, string recipientEmail, string subject, string body, string name, int? userId, CancellationToken cancellationToken)
  {
    try
    {
      await emailSender.SendAsync(recipientEmail, subject, body, cancellationToken: cancellationToken);
    }

    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      logger.LogError(exception, "The {Email} email to the user {UserId} isn't sent.", name, userId);
    }
  }

  private static string Html(string? value)
  {
    return WebUtility.HtmlEncode(value ?? string.Empty);
  }
}
