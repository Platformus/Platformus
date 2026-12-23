// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Base of the access token services: a derived service finds the user, and this one issues the tokens.
/// </summary>
public abstract class AccessTokenServiceBase : IAccessTokenService
{
  /// <summary>
  /// Issues and uses the refresh tokens.
  /// </summary>
  protected readonly IRefreshTokenService refreshTokenService;

  /// <summary>
  /// Creates the access tokens.
  /// </summary>
  protected readonly IAccessTokenGenerator accessTokenGenerator;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public AccessTokenServiceBase(IRefreshTokenService refreshTokenService, IAccessTokenGenerator accessTokenGenerator)
  {
    this.refreshTokenService = refreshTokenService;
    this.accessTokenGenerator = accessTokenGenerator;
  }

  /// <inheritdoc/>
  public abstract Task<AccessTokenResponse?> CreateAsync(AccessTokenRequest request, CancellationToken cancellationToken = default);

  /// <summary>
  /// Issues an access token and a new refresh token for the user.
  /// </summary>
  /// <param name="user">User with the roles and their permissions included.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Issued tokens.</returns>
  protected async Task<AccessTokenResponse> CreateAccessTokenAsync(User user, CancellationToken cancellationToken = default)
  {
    return new AccessTokenResponse {
      AccessToken = this.accessTokenGenerator.Generate(user),
      RefreshToken = await this.refreshTokenService.CreateAsync(user.Id, cancellationToken)
    };
  }
}
