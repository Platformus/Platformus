// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Platformus.Core.Admin.ApiClients;
using Platformus.Core.Api.Dto;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Gets the authentication state from the profile of the user (the name, the roles, and the permissions), as the tokens
/// are in the cookies the admin panel can't read (see <see cref="AccessTokenHandler"/>). The profile is loaded once and
/// again only when the user changes (see <see cref="NotifyUserChanged"/>).
/// </summary>
public class ProfileAuthenticationStateProvider : AuthenticationStateProvider
{
  private static readonly AuthenticationState Anonymous = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

  private readonly ProfileApiClient profileApiClient;
  private Task<AuthenticationState>? state;

  /// <summary>
  /// Creates the provider.
  /// </summary>
  public ProfileAuthenticationStateProvider(ProfileApiClient profileApiClient)
  {
    this.profileApiClient = profileApiClient;
  }

  /// <inheritdoc/>
  public override Task<AuthenticationState> GetAuthenticationStateAsync()
  {
    return this.state ??= this.LoadAsync();
  }

  /// <summary>
  /// Loads the profile again and notifies the components that the user has changed (e.g. after logging in or out or
  /// changing the name), so they get the new authentication state.
  /// </summary>
  public void NotifyUserChanged()
  {
    this.state = this.LoadAsync();
    this.NotifyAuthenticationStateChanged(this.state);
  }

  /// <summary>
  /// Makes the user anonymous without loading the profile (e.g. when the tokens can't be refreshed), so the components
  /// send the user to the login page.
  /// </summary>
  public void NotifyLoggedOut()
  {
    this.state = Task.FromResult(Anonymous);
    this.NotifyAuthenticationStateChanged(this.state);
  }

  private async Task<AuthenticationState> LoadAsync()
  {
    Profile? profile = await this.profileApiClient.GetAsync();

    if (profile == null)
      return Anonymous;

    // The roles are the role claims of the identity (e.g. user.IsInRole("Administrator")), the permissions are checked
    // by the policies (see AuthorizationOptionsExtensions.AddPermissionPolicies).
    IEnumerable<Claim> claims = [
      new Claim(ClaimsIdentity.DefaultNameClaimType, profile.Name ?? string.Empty),
      ..(profile.Roles ?? []).Select(code => new Claim(Shared.ClaimTypes.Role, code)),
      ..(profile.Permissions ?? []).Select(code => new Claim(Shared.ClaimTypes.Permission, code))
    ];

    return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "Platformus", ClaimsIdentity.DefaultNameClaimType, Shared.ClaimTypes.Role)));
  }
}
