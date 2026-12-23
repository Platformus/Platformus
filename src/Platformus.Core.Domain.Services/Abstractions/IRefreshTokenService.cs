// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Issues, rotates, and revokes refresh tokens.
/// </summary>
public interface IRefreshTokenService
{
  /// <summary>
  /// Issues a new refresh token for the user.
  /// </summary>
  /// <param name="userId">User ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Refresh token. Only its hash is stored, so it can't be got again.</returns>
  Task<string> CreateAsync(int userId, CancellationToken cancellationToken = default);

  /// <summary>
  /// Uses the refresh token, so it can't be used again (except within the reuse interval).
  /// </summary>
  /// <param name="refreshToken">Refresh token to use.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// User with the roles and permissions the token is issued to, or <c>null</c> if the token is invalid, expired, or revoked.
  /// </returns>
  Task<User?> UseAsync(string refreshToken, CancellationToken cancellationToken = default);

  /// <summary>
  /// Revokes the refresh token (e.g. when the user logs out). Does nothing if there is no such token.
  /// </summary>
  /// <param name="refreshToken">Refresh token to revoke.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);

  /// <summary>
  /// Revokes all the refresh tokens of the user (e.g. when the password is changed), so the user is logged out everywhere.
  /// </summary>
  /// <param name="userId">User ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task RevokeAllAsync(int userId, CancellationToken cancellationToken = default);
}
