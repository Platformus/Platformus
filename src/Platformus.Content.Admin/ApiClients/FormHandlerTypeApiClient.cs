// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto;

namespace Platformus.Content.Admin.ApiClients;

/// <summary>
/// Gets the form handlers available on the server, including the ones added by the app.
/// </summary>
public class FormHandlerTypeApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public FormHandlerTypeApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Gets the form handlers with their parameters.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Handlers, or an empty list if the request failed.</returns>
  public async Task<List<FormHandlerType>> GetAllAsync(CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.GetAsync("/api/v1/form-handler-types", cancellationToken);

    return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<FormHandlerType>>(cancellationToken) ?? [] : [];
  }
}
