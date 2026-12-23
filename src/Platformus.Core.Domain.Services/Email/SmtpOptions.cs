// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel.DataAnnotations;

namespace Platformus.Core.Domain.Services.Email;

/// <summary>
/// Email sending parameters, the "Smtp" configuration section. They are validated when an email is sent.
/// </summary>
public class SmtpOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "Smtp";

  /// <summary>
  /// SMTP server host name or IP address.
  /// </summary>
  [Required]
  public string? Host { get; set; }

  /// <summary>
  /// SMTP server port, 587 by default.
  /// </summary>
  [Range(1, 65535)]
  public int Port { get; set; } = 587;

  /// <summary>
  /// Whether the connection is encrypted, <c>true</c> by default.
  /// </summary>
  public bool UseSsl { get; set; } = true;

  /// <summary>
  /// User name to authenticate on the server. No authentication if not set.
  /// </summary>
  public string? Username { get; set; }

  /// <summary>
  /// Password to authenticate on the server.
  /// Keep it out of the source code (e.g. in user secrets or environment variables).
  /// </summary>
  public string? Password { get; set; }

  /// <summary>
  /// Email address the emails are sent from.
  /// </summary>
  [Required, EmailAddress]
  public string? SenderEmail { get; set; }

  /// <summary>
  /// Sender name. Only the email address is shown if not set.
  /// </summary>
  public string? SenderName { get; set; }
}
