// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Api.Dto;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Client of the profile API: the personal data of the logged-in user.
/// The credentials are changed by <see cref="AccountApiClient"/>.
/// </summary>
public class ProfileApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public ProfileApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Gets the profile of the logged-in user.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Profile, or <c>null</c> if the request failed.</returns>
  public async Task<Profile?> GetAsync(CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.GetAsync("/api/v1/profile", cancellationToken);

    return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Profile>(cancellationToken) : null;
  }

  /// <summary>
  /// Updates the personal data of the logged-in user.
  /// </summary>
  /// <param name="profile">Profile.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the profile is updated.</returns>
  public async Task<bool> PutAsync(Profile profile, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PutAsJsonAsync("/api/v1/profile", profile, cancellationToken)).IsSuccessStatusCode;
  }
}
