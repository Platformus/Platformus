// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Client of the access token API. The tokens are set to the cookies the admin panel can't read, and they are refreshed
/// by the HTTP client itself (see <see cref="Services.AccessTokenHandler"/>).
/// </summary>
public class AccessTokenApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public AccessTokenApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Issues the tokens by credentials.
  /// </summary>
  /// <param name="accessToken">Request with credentials.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// <c>true</c> if the tokens are issued, <c>false</c> if the request failed (e.g. the credentials are invalid).
  /// </returns>
  public async Task<bool> PostAsync(Api.Dto.AccessToken.Post.AccessToken accessToken, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PostAsJsonAsync("/api/v1/access-tokens?usecookies=true", accessToken, cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Revokes the refresh token and deletes the cookies of the tokens.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task RevokeAsync(CancellationToken cancellationToken = default)
  {
    await this.httpClient.PostAsJsonAsync("/api/v1/access-tokens/revoke?usecookies=true", new Api.Dto.AccessToken.Post.AccessToken(), cancellationToken);
  }
}
