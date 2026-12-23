// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services.Abstractions;

/// <summary>
/// Logs the admin panel user in and out.
/// </summary>
public interface IAuthService
{
  /// <summary>
  /// Checks whether the user is logged in.
  /// </summary>
  /// <returns><c>true</c> if the user is logged in.</returns>
  Task<bool> IsAuthenticatedAsync();

  /// <summary>
  /// Logs the user in by email and password.
  /// </summary>
  /// <param name="email">User's email.</param>
  /// <param name="password">User's password.</param>
  /// <returns><c>true</c> if logged in, <c>false</c> if the credentials are invalid or the request failed.</returns>
  Task<bool> LogInAsync(string email, string password);

  /// <summary>
  /// Loads the user again (e.g. after the name is changed), so the pages show the changes.
  /// </summary>
  Task ReloadUserAsync();

  /// <summary>
  /// Logs the user out, revoking the refresh token.
  /// </summary>
  Task LogOutAsync();
}
