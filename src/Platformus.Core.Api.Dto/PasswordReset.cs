// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// New password set by the link from the password reset email.
/// </summary>
public class PasswordReset
{
  /// <summary>
  /// Token from the link.
  /// </summary>
  public string? Token { get; set; }

  /// <summary>
  /// New password.
  /// </summary>
  public string? Password { get; set; }

  /// <summary>
  /// New password once again, to make sure it's typed correctly.
  /// </summary>
  public string? PasswordConfirmation { get; set; }
}
