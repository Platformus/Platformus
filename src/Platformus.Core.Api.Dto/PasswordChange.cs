// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Change of the logged-in user's password.
/// </summary>
public class PasswordChange
{
  /// <summary>
  /// Current password, to make sure it's the user who changes it.
  /// </summary>
  public string? CurrentPassword { get; set; }

  /// <summary>
  /// New password.
  /// </summary>
  public string? NewPassword { get; set; }

  /// <summary>
  /// New password once again, to make sure it's typed correctly.
  /// </summary>
  public string? NewPasswordConfirmation { get; set; }
}
