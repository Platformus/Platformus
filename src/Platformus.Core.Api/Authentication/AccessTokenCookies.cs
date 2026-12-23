// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.Core.Api.Authentication;

/// <summary>
/// The access and refresh tokens in the cookies, for the apps in the browsers (e.g. the admin panel): the scripts of
/// the pages can't read them (they are HttpOnly), so a script injected into a page can't steal them. A client asks for
/// them by the "usecookies=true" parameter of the token requests (see
/// <see cref="Controllers.AccessTokensController"/>), the other clients get the tokens in the responses and send the
/// access token in the header. The cookies are sent only to the API (the refresh token only to the token requests) and
/// only from the same site (SameSite=Strict), and they are taken only from the requests with the "X-Requested-With"
/// header (of any value): a page of another site (even of another subdomain of the same site) can't add it without the
/// permission of CORS, so it can't make the requests on behalf of the user (CSRF).
/// </summary>
internal static class AccessTokenCookies
{
  private const string AccessTokenCookieName = "platformus-access-token";
  private const string RefreshTokenCookieName = "platformus-refresh-token";
  private const string HeaderName = "X-Requested-With";
  private const string AccessTokenPath = "/api";
  private const string RefreshTokenPath = "/api/v1/access-tokens";

  /// <summary>
  /// Checks whether the request has the header the cookies are taken with.
  /// </summary>
  public static bool CanBeUsed(HttpRequest request)
  {
    return request.Headers.ContainsKey(HeaderName);
  }

  /// <summary>
  /// Gets the access token of the cookie, if the request has the header.
  /// </summary>
  public static string? GetAccessToken(HttpRequest request)
  {
    return CanBeUsed(request) ? request.Cookies[AccessTokenCookieName] : null;
  }

  /// <summary>
  /// Gets the refresh token of the cookie, if the request has the header.
  /// </summary>
  public static string? GetRefreshToken(HttpRequest request)
  {
    return CanBeUsed(request) ? request.Cookies[RefreshTokenCookieName] : null;
  }

  /// <summary>
  /// Sets the cookies of the tokens, they expire with the tokens.
  /// </summary>
  public static void Set(HttpContext context, AccessTokenResponse tokens)
  {
    IServiceProvider services = context.RequestServices;
    int accessTokenExpires = services.GetRequiredService<IOptions<AccessTokenGeneratorOptions>>().Value.Expires;
    int refreshTokenExpires = services.GetRequiredService<IOptions<RefreshTokenOptions>>().Value.Expires;

    context.Response.Cookies.Append(AccessTokenCookieName, tokens.AccessToken, CreateOptions(context.Request, AccessTokenPath, TimeSpan.FromMinutes(accessTokenExpires)));
    context.Response.Cookies.Append(RefreshTokenCookieName, tokens.RefreshToken, CreateOptions(context.Request, RefreshTokenPath, TimeSpan.FromMinutes(refreshTokenExpires)));
  }

  /// <summary>
  /// Deletes the cookies of the tokens.
  /// </summary>
  public static void Delete(HttpContext context)
  {
    context.Response.Cookies.Delete(AccessTokenCookieName, CreateOptions(context.Request, AccessTokenPath));
    context.Response.Cookies.Delete(RefreshTokenCookieName, CreateOptions(context.Request, RefreshTokenPath));
  }

  // The cookies are always secure, so they are never sent over plain HTTP (e.g. behind a proxy that terminates HTTPS,
  // where the request itself comes over HTTP). The browsers treat "http://localhost" as a secure origin, so it works
  // during the development too.
  private static CookieOptions CreateOptions(HttpRequest request, string path, TimeSpan? maxAge = null)
  {
    return new CookieOptions {
      HttpOnly = true,
      Secure = true,
      SameSite = SameSiteMode.Strict,
      Path = request.PathBase + path,
      MaxAge = maxAge,
      IsEssential = true
    };
  }
}
