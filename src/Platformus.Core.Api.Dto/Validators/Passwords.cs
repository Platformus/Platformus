// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Requirements for the new passwords.
/// </summary>
public static class Passwords
{
  /// <summary>
  /// Minimum length of a new password.
  /// </summary>
  public const int MinimumLength = 8;

  /// <summary>
  /// Maximum length of a password.
  /// </summary>
  public const int MaximumLength = 64;

  /// <summary>
  /// Message shown when the confirmation doesn't match the password.
  /// </summary>
  public const string MismatchMessage = "The passwords don't match.";
}
