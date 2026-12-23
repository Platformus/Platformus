// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Mvc;
using Platformus.Core.Api.Authentication;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Api.Controllers;

/// <summary>
/// Issues access tokens and revokes refresh tokens.
/// The apps in the browsers (e.g. the admin panel) get the tokens in the cookies (see
/// <see cref="AccessTokenCookies"/>): they pass the "usecookies=true" parameter and the "X-Requested-With" header, and
/// the refresh token is taken from the cookie then.
/// </summary>
[Route("api/v1/access-tokens")]
[ApiExplorerSettings]
public class AccessTokensController : ControllerBase
{
  private readonly IEnumerable<IAccessTokenService> accessTokenServices;
  private readonly IRefreshTokenService refreshTokenService;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public AccessTokensController(IEnumerable<IAccessTokenService> accessTokenServices, IRefreshTokenService refreshTokenService)
  {
    this.accessTokenServices = accessTokenServices;
    this.refreshTokenService = refreshTokenService;
  }

  /// <summary>
  /// Issues an access token by credentials or a refresh token.
  /// A used refresh token can't be used again, a new one is issued.
  /// </summary>
  /// <param name="accessToken">
  /// Credentials or a refresh token (the refresh token is taken from the cookie if the cookies are used).
  /// </param>
  /// <param name="useCookies">Whether the tokens are set to the cookies instead of the response.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the tokens (204 if they are set to the cookies), or 400 if the request is invalid (the same message for
  /// any invalid credentials).
  /// </returns>
  [HttpPost]
  public async Task<ActionResult<Dto.AccessToken.Get.AccessToken>> PostAsync([FromBody] Dto.AccessToken.Post.AccessToken? accessToken, [FromQuery(Name = "usecookies")] bool useCookies = false, CancellationToken cancellationToken = default)
  {
    if (accessToken == null)
      return this.Invalid("The access token request is required.");

    if (useCookies && !AccessTokenCookies.CanBeUsed(this.Request))
      return this.Invalid("The X-Requested-With header is required to use the cookies.");

    // A refresh token (of the request or of the cookie) is used only without the credentials, so the invalid ones can't
    // log the user in by it.
    bool isRefresh = string.IsNullOrEmpty(accessToken.Identifier) && (useCookies || !string.IsNullOrEmpty(accessToken.RefreshToken));
    AccessTokenRequest request = new AccessTokenRequest {
      Identifier = accessToken.Identifier,
      Secret = accessToken.Secret,
      Extra = accessToken.Extra,
      RefreshToken = !isRefresh ? null : useCookies ? AccessTokenCookies.GetRefreshToken(this.Request) : accessToken.RefreshToken
    };

    AccessTokenResponse? response = null;

    // Each service supports its own way of issuing the access tokens (e.g. by the email and password, or by the refresh token).
    foreach (IAccessTokenService accessTokenService in this.accessTokenServices)
    {
      response = await accessTokenService.CreateAsync(request, cancellationToken);

      if (response != null) break;
    }

    // The same message for any invalid credentials, so it doesn't reveal whether the user exists.
    if (response == null)
      return this.Invalid(isRefresh ? "The refresh token is invalid." : "The email or password is invalid.");

    if (useCookies)
    {
      AccessTokenCookies.Set(this.HttpContext, response);
      return this.NoContent();
    }

    // The token endpoints respond with 200 (as in OAuth 2.0), as the tokens are not resources with their own addresses.
    return this.Ok(new Dto.AccessToken.Get.AccessToken { Id = response.AccessToken, RefreshToken = response.RefreshToken });
  }

  /// <summary>
  /// Revokes the refresh token (e.g. when the user logs out).
  /// The response is the same whether the token is valid or not.
  /// </summary>
  /// <param name="accessToken">
  /// Request with the refresh token (the refresh token is taken from the cookie if the cookies are used).
  /// </param>
  /// <param name="useCookies">Whether the tokens are in the cookies, they are deleted then.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, or 400 if there is no refresh token.</returns>
  [HttpPost("revoke")]
  public async Task<IActionResult> RevokeAsync([FromBody] Dto.AccessToken.Post.AccessToken? accessToken, [FromQuery(Name = "usecookies")] bool useCookies = false, CancellationToken cancellationToken = default)
  {
    if (useCookies)
    {
      if (!AccessTokenCookies.CanBeUsed(this.Request))
        return this.Invalid("The X-Requested-With header is required to use the cookies.");

      string? refreshToken = AccessTokenCookies.GetRefreshToken(this.Request);

      // The cookies are deleted even without the refresh token (e.g. it's expired), as the user logs out anyway.
      if (!string.IsNullOrEmpty(refreshToken))
        await this.refreshTokenService.RevokeAsync(refreshToken, cancellationToken);

      AccessTokenCookies.Delete(this.HttpContext);
      return this.NoContent();
    }

    if (accessToken == null || string.IsNullOrEmpty(accessToken.RefreshToken))
      return this.Invalid("The refresh token is required.");

    await this.refreshTokenService.RevokeAsync(accessToken.RefreshToken, cancellationToken);

    return this.NoContent();
  }

  // The validation error that isn't about a specific value of the request.
  private ActionResult Invalid(string message)
  {
    this.ModelState.AddModelError(string.Empty, message);
    return this.ValidationProblem(this.ModelState);
  }
}
