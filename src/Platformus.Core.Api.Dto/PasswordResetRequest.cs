// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Request to send the password reset link to the email.
/// </summary>
public class PasswordResetRequest
{
  /// <summary>
  /// Email the user logs in with.
  /// </summary>
  public string? Email { get; set; }
}
