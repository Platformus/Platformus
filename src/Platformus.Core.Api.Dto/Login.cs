// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Email and password entered on the login page.
/// </summary>
public class Login
{
  /// <summary>
  /// User's email.
  /// </summary>
  public string? Email { get; set; }

  /// <summary>
  /// User's password.
  /// </summary>
  public string? Password { get; set; }
}
