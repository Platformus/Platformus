// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Request to change the logged-in user's email. The email is changed once the link sent to the new one is followed.
/// </summary>
public class EmailChangeRequest
{
  /// <summary>
  /// New email.
  /// </summary>
  public string? Email { get; set; }

  /// <summary>
  /// Current password, to make sure it's the user who changes the email.
  /// </summary>
  public string? Password { get; set; }
}
