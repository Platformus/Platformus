// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Issues access tokens in one of the ways (e.g. by email and password, or by a refresh token).
/// All the registered services are tried in turn.
/// </summary>
public interface IAccessTokenService
{
  /// <summary>
  /// Issues an access token and a new refresh token if this service supports the request and it's valid.
  /// </summary>
  /// <param name="request">Request with credentials or a refresh token.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Issued tokens, or <c>null</c> if the request isn't supported or isn't valid.</returns>
  Task<AccessTokenResponse?> CreateAsync(AccessTokenRequest request, CancellationToken cancellationToken = default);
}
