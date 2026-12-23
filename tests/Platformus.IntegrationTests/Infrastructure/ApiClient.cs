// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// HTTP client of the API with an optional bearer token (an access token or an API key) and the JSON helpers.
/// </summary>
public class ApiClient
{
  /// <summary>
  /// JSON options of the API (camel case).
  /// </summary>
  public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

  private readonly HttpClient httpClient;

  /// <summary>
  /// Bearer token sent with the requests (null for anonymous requests).
  /// </summary>
  public string? Token { get; }

  /// <summary>
  /// Creates the client.
  /// </summary>
  public ApiClient(HttpClient httpClient, string? token = null)
  {
    this.httpClient = httpClient;
    this.Token = token;
  }

  /// <summary>
  /// Returns a client with the same connection and another bearer token.
  /// </summary>
  public ApiClient WithToken(string? token)
  {
    return new ApiClient(this.httpClient, token);
  }

  /// <summary>
  /// Returns an anonymous client with the same connection.
  /// </summary>
  public ApiClient Anonymous()
  {
    return new ApiClient(this.httpClient);
  }

  /// <summary>
  /// Sends a request with an optional JSON body and headers.
  /// </summary>
  public Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, IDictionary<string, string>? headers = null)
  {
    HttpRequestMessage request = new HttpRequestMessage(method, url);

    if (body != null)
      request.Content = body is HttpContent content ? content : new StringContent(body is string json ? json : JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

    if (this.Token != null)
      request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", this.Token);

    foreach (KeyValuePair<string, string> header in headers ?? new Dictionary<string, string>())
      request.Headers.TryAddWithoutValidation(header.Key, header.Value);

    return this.httpClient.SendAsync(request, TestContext.Current.CancellationToken);
  }

  /// <summary>
  /// Sends a GET request.
  /// </summary>
  public Task<HttpResponseMessage> GetAsync(string url, IDictionary<string, string>? headers = null) => this.SendAsync(HttpMethod.Get, url, null, headers);

  /// <summary>
  /// Sends a POST request with a JSON body (a string is sent as it is).
  /// </summary>
  public Task<HttpResponseMessage> PostAsync(string url, object? body, IDictionary<string, string>? headers = null) => this.SendAsync(HttpMethod.Post, url, body ?? new { }, headers);

  /// <summary>
  /// Sends a PUT request with a JSON body.
  /// </summary>
  public Task<HttpResponseMessage> PutAsync(string url, object? body, IDictionary<string, string>? headers = null) => this.SendAsync(HttpMethod.Put, url, body ?? new { }, headers);

  /// <summary>
  /// Sends a PATCH request with a JSON Patch body.
  /// </summary>
  public Task<HttpResponseMessage> PatchAsync(string url, object patch)
  {
    return this.SendAsync(HttpMethod.Patch, url, new StringContent(JsonSerializer.Serialize(patch, JsonOptions), Encoding.UTF8, "application/json-patch+json"));
  }

  /// <summary>
  /// Sends a DELETE request.
  /// </summary>
  public Task<HttpResponseMessage> DeleteAsync(string url, IDictionary<string, string>? headers = null) => this.SendAsync(HttpMethod.Delete, url, null, headers);

  /// <summary>
  /// Sends a GET request and returns the JSON of the response, which must be successful.
  /// </summary>
  public async Task<JsonNode> GetJsonAsync(string url)
  {
    return await ReadJsonAsync(await this.GetAsync(url), HttpStatusCode.OK);
  }

  /// <summary>
  /// Sends a POST request and returns the JSON of the response, which must have the status.
  /// </summary>
  public async Task<JsonNode> PostJsonAsync(string url, object? body, HttpStatusCode expectedStatus = HttpStatusCode.Created)
  {
    return await ReadJsonAsync(await this.PostAsync(url, body), expectedStatus);
  }

  /// <summary>
  /// Reads the JSON of the response, checking its status first (the body is in the failure message).
  /// </summary>
  public static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response, HttpStatusCode? expectedStatus = null)
  {
    string content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    if (expectedStatus != null)
      Assert.True(response.StatusCode == expectedStatus, $"Expected {(int)expectedStatus} but got {(int)response.StatusCode}: {content}");

    return JsonNode.Parse(content)!;
  }
}
