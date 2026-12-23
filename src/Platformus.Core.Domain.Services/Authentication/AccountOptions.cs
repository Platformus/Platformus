// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Parameters of the account emails (the password reset and the email change), the "Account" configuration section.
/// </summary>
public class AccountOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "Account";

  /// <summary>
  /// Lifetime of the password reset links in minutes, 60 by default.
  /// </summary>
  public int PasswordResetExpires { get; set; } = 60;

  /// <summary>
  /// Lifetime of the email change confirmation links in minutes, 60 by default.
  /// </summary>
  public int EmailChangeExpires { get; set; } = 60;

  /// <summary>
  /// Admin panel URL the links in the emails lead to (e.g. "https://example.com/admin"), required. It isn't taken from
  /// the requests, as their host name can't be trusted.
  /// </summary>
  public string Url { get; set; } = string.Empty;
}
