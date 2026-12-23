// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text;
using Platformus.Content.Api.Dto;
using Platformus.Core.Admin.Services;

namespace Platformus.Content.Admin.ApiClients;

/// <summary>
/// Exports the data model (the classes with their members and API methods) to a file and imports it from one.
/// The files are passed as they are (the JSON text), so the server checks them.
/// </summary>
public class DataModelApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public DataModelApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Exports the classes, with the classes their relations refer to.
  /// </summary>
  /// <param name="classIds">IDs of the classes, or null for all of them.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>JSON of the data model, or <c>null</c> if the request failed.</returns>
  public async Task<string?> ExportAsync(IEnumerable<int>? classIds = null, CancellationToken cancellationToken = default)
  {
    string url = classIds == null ? "/api/v1/data-model/export" : $"/api/v1/data-model/export?classids={string.Join(",", classIds)}";
    HttpResponseMessage response = await this.httpClient.GetAsync(url, cancellationToken);

    return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(cancellationToken) : null;
  }

  /// <summary>
  /// Checks what the import of the data model does, without importing it.
  /// </summary>
  /// <param name="json">JSON of the data model (the content of the file).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Plan (with the errors, if it can't be imported or isn't a data model), or <c>null</c> if the request failed.</returns>
  public async Task<DataModelImportPlan?> PlanAsync(string json, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.PostAsync("/api/v1/data-model/import/plan", CreateContent(json), cancellationToken);

    return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<DataModelImportPlan>(cancellationToken) : null;
  }

  /// <summary>
  /// Imports the data model. Nothing is imported if there is an error.
  /// </summary>
  /// <param name="json">JSON of the data model (the content of the file).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Plan of what is done or with the errors, or <c>null</c> if the request failed.</returns>
  public async Task<DataModelImportPlan?> ImportAsync(string json, CancellationToken cancellationToken = default)
  {
    HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/data-model/import") { Content = CreateContent(json) };

    // The plan with the errors is returned with 400 (e.g. the data model is changed on the server after it was checked)
    // and is shown by the page, so the error handler doesn't show it again.
    request.Options.Set(ApiErrorHandler.IsSilent, true);

    HttpResponseMessage response = await this.httpClient.SendAsync(request, cancellationToken);

    if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.BadRequest && response.Content.Headers.ContentType?.MediaType == "application/json")
      return await response.Content.ReadFromJsonAsync<DataModelImportPlan>(cancellationToken);

    return null;
  }

  private static StringContent CreateContent(string json)
  {
    return new StringContent(json, Encoding.UTF8, "application/json");
  }
}
