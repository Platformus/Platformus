// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Sends the API requests with the tokens in the cookies: the API sets them to the HttpOnly cookies the scripts can't
/// read (so a script injected into a page can't steal them), and it takes them only with the "X-Requested-With" header,
/// so another site can't make the requests on behalf of the user. The short-lived access token expires, then the API
/// responds with 401, so the tokens are refreshed (by the refresh token of its cookie) and the request is sent again.
/// If the tokens can't be refreshed or the API rejects them anyway, the user is logged out.
/// </summary>
public class AccessTokenHandler : DelegatingHandler
{
  private const string AccessTokensPath = "/api/v1/access-tokens";

  private readonly Uri apiBaseAddress;
  private readonly Func<ProfileAuthenticationStateProvider> getAuthenticationStateProvider;
  private readonly SemaphoreSlim semaphore = new SemaphoreSlim(1, 1);

  // The number of the refreshes and the result of the last one, so the requests that got 401 at the same time refresh
  // the tokens once.
  private int refreshCount;
  private bool isRefreshed;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  /// <param name="apiBaseAddress">API base address. The header is added only to the requests to it.</param>
  /// <param name="getAuthenticationStateProvider">
  /// Gets the authentication state provider. It's resolved when needed, as it depends on the HTTP client this handler
  /// belongs to.
  /// </param>
  /// <param name="innerHandler">Next handler of the HTTP client.</param>
  public AccessTokenHandler(Uri apiBaseAddress, Func<ProfileAuthenticationStateProvider> getAuthenticationStateProvider, HttpMessageHandler innerHandler)
  {
    this.apiBaseAddress = apiBaseAddress;
    this.getAuthenticationStateProvider = getAuthenticationStateProvider;
    this.InnerHandler = innerHandler;
  }

  /// <inheritdoc/>
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    if (request.RequestUri == null || !this.apiBaseAddress.IsBaseOf(request.RequestUri))
      return await base.SendAsync(request, cancellationToken);

    AddHeader(request);

    // The requests that issue and revoke the tokens don't need the access token.
    if (request.RequestUri.AbsolutePath.StartsWith(AccessTokensPath, StringComparison.OrdinalIgnoreCase))
      return await base.SendAsync(request, cancellationToken);

    // The content is buffered, so the request can be sent again after the tokens are refreshed.
    if (request.Content != null)
      await request.Content.LoadIntoBufferAsync(cancellationToken);

    int refreshCount = this.refreshCount;
    HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

    if (response.StatusCode != HttpStatusCode.Unauthorized)
      return response;

    if (await this.RefreshAsync(refreshCount))
    {
      response.Dispose();
      response = await base.SendAsync(request, cancellationToken);
    }

    // The tokens can't be refreshed (e.g. the refresh token is expired or revoked) or the API rejects them anyway (e.g.
    // the user is deleted), so the user has to log in again.
    if (response.StatusCode == HttpStatusCode.Unauthorized)
      this.getAuthenticationStateProvider().NotifyLoggedOut();

    return response;
  }

  // Refreshes the tokens, unless another request has already done it after the given number of the refreshes (then
  // its result is returned). The refresh isn't canceled with the request: the server replaces the refresh token, so the
  // new one is saved even if the page doesn't need the response anymore (otherwise the next refresh would fail and log
  // the user out).
  private async Task<bool> RefreshAsync(int refreshCount)
  {
    await this.semaphore.WaitAsync();

    try
    {
      if (this.refreshCount != refreshCount)
        return this.isRefreshed;

      using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri(this.apiBaseAddress, $"{AccessTokensPath}?usecookies=true")) {
        Content = JsonContent.Create(new Api.Dto.AccessToken.Post.AccessToken())
      };

      AddHeader(request);

      // The refresh token may be expired, then the user is just sent to the login page without an error.
      request.Options.Set(ApiErrorHandler.IsSilent, true);

      using HttpResponseMessage response = await base.SendAsync(request, CancellationToken.None);

      this.isRefreshed = response.IsSuccessStatusCode;
      this.refreshCount++;
      return this.isRefreshed;
    }

    finally
    {
      this.semaphore.Release();
    }
  }

  // The API takes the tokens from the cookies only with this header (another site can't add it without the permission
  // of CORS).
  private static void AddHeader(HttpRequestMessage request)
  {
    request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
  }
}
