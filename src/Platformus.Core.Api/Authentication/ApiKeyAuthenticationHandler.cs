// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.Core.Api.Authentication;

/// <summary>
/// Authenticates the Platformus users by the API keys sent as the bearer tokens ("Authorization: Bearer pfk_...").
/// The user gets the same claims as with an access token, so the user's roles and permissions apply.
/// </summary>
public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
  private const string BearerPrefix = "Bearer ";

  private readonly IApiKeyService apiKeyService;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IApiKeyService apiKeyService
  ) : base(options, logger, encoder)
  {
    this.apiKeyService = apiKeyService;
  }

  /// <summary>
  /// Gets the bearer token from the Authorization header of the request.
  /// </summary>
  /// <param name="request">Request.</param>
  /// <returns>Token, or null if the request doesn't have one.</returns>
  public static string? GetBearerToken(HttpRequest request)
  {
    string? authorization = request.Headers.Authorization;

    if (authorization?.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase) != true)
      return null;

    return authorization[BearerPrefix.Length..].Trim();
  }

  /// <inheritdoc/>
  protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
  {
    string? key = GetBearerToken(this.Request);

    if (!this.apiKeyService.IsApiKey(key))
      return AuthenticateResult.NoResult();

    User? user = await this.apiKeyService.GetUserAsync(key!, this.Context.RequestAborted);

    if (user == null)
      return AuthenticateResult.Fail("The API key is invalid or revoked.");

    ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(UserClaims.Create(user), this.Scheme.Name));

    return AuthenticateResult.Success(new AuthenticationTicket(principal, this.Scheme.Name));
  }

  /// <inheritdoc/>
  protected override Task HandleChallengeAsync(AuthenticationProperties properties)
  {
    // The same challenge as the access tokens have, as both are the bearer tokens.
    this.Response.Headers.WWWAuthenticate = "Bearer";
    return base.HandleChallengeAsync(properties);
  }
}
