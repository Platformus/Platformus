// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Admin.ApiClients;
using Platformus.Core.Admin.Services.Abstractions;
using Platformus.Core.Api.Dto.AccessToken.Post;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Logs the user in and out. The API keeps the tokens in the cookies (see <see cref="AccessTokenHandler"/>).
/// </summary>
public class AuthService : IAuthService
{
  private readonly ProfileAuthenticationStateProvider authenticationStateProvider;
  private readonly AccessTokenApiClient accessTokenApiClient;
  private readonly NavNotifier navNotifier;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public AuthService(ProfileAuthenticationStateProvider authenticationStateProvider, AccessTokenApiClient accessTokenApiClient, NavNotifier navNotifier)
  {
    this.authenticationStateProvider = authenticationStateProvider;
    this.accessTokenApiClient = accessTokenApiClient;
    this.navNotifier = navNotifier;
  }

  /// <inheritdoc/>
  public async Task<bool> IsAuthenticatedAsync()
  {
    return (await this.authenticationStateProvider.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated == true;
  }

  /// <inheritdoc/>
  public async Task<bool> LogInAsync(string email, string password)
  {
    if (!await this.accessTokenApiClient.PostAsync(new AccessToken { Identifier = email, Secret = password }))
      return false;

    await this.ReloadUserAsync();
    return true;
  }

  /// <inheritdoc/>
  public async Task ReloadUserAsync()
  {
    this.authenticationStateProvider.NotifyUserChanged();

    // The menu links depend on the user's permissions (e.g. the classes are loaded only for the content editors).
    await this.navNotifier.NotifyChangedAsync();
  }

  /// <inheritdoc/>
  public async Task LogOutAsync()
  {
    // The refresh token can't be used anymore, even if it was stolen.
    await this.accessTokenApiClient.RevokeAsync();
    this.authenticationStateProvider.NotifyLoggedOut();
  }
}
