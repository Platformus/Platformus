// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Issues access tokens by refresh token, rotating it.
/// </summary>
public class RefreshTokenAccessTokenService : AccessTokenServiceBase
{
  /// <summary>
  /// Creates the service.
  /// </summary>
  public RefreshTokenAccessTokenService(IRefreshTokenService refreshTokenService, IAccessTokenGenerator accessTokenGenerator)
    : base(refreshTokenService, accessTokenGenerator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Uses <see cref="AccessTokenRequest.RefreshToken"/>.
  /// </remarks>
  public override async Task<AccessTokenResponse?> CreateAsync(AccessTokenRequest request, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrEmpty(request.RefreshToken)) return null;

    // The refresh token is rotated: it can't be used anymore, and a new one is issued.
    User? user = await this.refreshTokenService.UseAsync(request.RefreshToken, cancellationToken);

    return user == null ? null : await this.CreateAccessTokenAsync(user, cancellationToken);
  }
}
