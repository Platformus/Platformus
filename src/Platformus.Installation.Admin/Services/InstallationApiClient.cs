// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Installation.Admin.Services;

/// <summary>
/// Client of the installation API.
/// </summary>
public class InstallationApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public InstallationApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Checks whether the app is installed.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if installed, <c>false</c> if not, <c>null</c> if the API is unavailable.</returns>
  public async Task<bool?> GetAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      return (await this.httpClient.GetFromJsonAsync<InstallationState>("/api/v1/installation", cancellationToken))?.IsInstalled;
    }

    catch (HttpRequestException)
    {
      return null;
    }
  }

  /// <summary>
  /// Installs the app, creating the administrator from the server configuration.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// <c>true</c> if the app is installed afterwards, <c>false</c> if the configuration has no administrator
  /// credentials, <c>null</c> if the request failed.
  /// </returns>
  public async Task<bool?> PostAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      HttpResponseMessage response = await this.httpClient.PostAsync("/api/v1/installation", null, cancellationToken);

      if (!response.IsSuccessStatusCode)
        return null;

      return (await response.Content.ReadFromJsonAsync<InstallationState>(cancellationToken))?.IsInstalled;
    }

    catch (HttpRequestException)
    {
      return null;
    }
  }

  private sealed class InstallationState
  {
    public bool IsInstalled { get; set; }
  }
}
