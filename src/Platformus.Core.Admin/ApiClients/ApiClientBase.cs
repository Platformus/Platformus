// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Extensions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Base of the default API clients (see <see cref="ApiClient1K{TKey, TDto, TFilter}"/> and
/// <see cref="ApiClient2K{TKey1, TKey2, TDto, TFilter}"/>):
/// the requests that don't depend on the key, and the ones that do, by the key segments of the URL (e.g. "1/2" for "/api/v1/user-roles/1/2").
/// The members are virtual, so a derived client can customize the requests.
/// </summary>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public abstract class ApiClientBase<TDto, TFilter> : IApiClient<TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// API HTTP client.
  /// </summary>
  protected HttpClient HttpClient { get; }

  /// <summary>
  /// API route (e.g. "/api/v1/users").
  /// </summary>
  protected string UrlSegment { get; }

  /// <summary>
  /// Creates a client of the route set by the <c>Magicalized</c> attribute of the DTO.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  protected ApiClientBase(HttpClient httpClient) : this(httpClient, typeof(TDto).GetCustomAttribute<MagicalizedAttribute>()?.Route ?? string.Empty) { }

  /// <summary>
  /// Creates a client of the given route.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  /// <param name="urlSegment">API route (e.g. "/api/v1/users").</param>
  protected ApiClientBase(HttpClient httpClient, string urlSegment)
  {
    this.HttpClient = httpClient;
    this.UrlSegment = urlSegment;
  }

  /// <inheritdoc/>
  public virtual async Task<IPagedEnumerable<TDto>?> GetAllAsync(TFilter? filter = null, string? sort = null, int? offset = null, int? limit = null, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default)
  {
    string uri = $"{this.UrlSegment}?{filter?.ToQueryString()}&sort={sort}&offset={offset ?? 0}&limit={limit ?? 10}&include={GetInclude(inclusions)}";
    HttpResponseMessage response = await this.HttpClient.GetAsync(uri, cancellationToken);

    if (!response.IsSuccessStatusCode)
      return null;

    IEnumerable<TDto>? items = await response.Content.ReadFromJsonAsync<IEnumerable<TDto>>(cancellationToken);

    return items == null ? null : PagedList<TDto>.Create(items, response);
  }

  /// <inheritdoc/>
  public virtual async Task<ApiResult<TDto>> PostAsync(TDto dto, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.HttpClient.PostAsJsonAsync(this.UrlSegment, dto, cancellationToken);

    return response.IsSuccessStatusCode ? ApiResult<TDto>.Succeeded(await response.Content.ReadFromJsonAsync<TDto>(cancellationToken)) : ApiResult<TDto>.Failed();
  }

  /// <inheritdoc/>
  public virtual async Task<ApiResult<TDto>> PutAsync(TDto dto, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.HttpClient.PutAsJsonAsync(this.UrlSegment, dto, cancellationToken);

    // The updated item isn't read, as the API may return no content.
    return response.IsSuccessStatusCode ? ApiResult<TDto>.Succeeded(dto) : ApiResult<TDto>.Failed();
  }

  /// <summary>
  /// Gets a DTO by the key segments of the URL (e.g. "1/2").
  /// </summary>
  /// <param name="key">Key segments.</param>
  /// <param name="inclusions">Related objects to include.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>DTO, or <c>null</c> if it doesn't exist or the request failed.</returns>
  protected async Task<TDto?> GetByKeyAsync(string key, IEnumerable<Inclusion<TDto>>? inclusions, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.HttpClient.GetAsync($"{this.UrlSegment}/{key}?include={GetInclude(inclusions)}", cancellationToken);

    if (!response.IsSuccessStatusCode)
      return null;

    return await response.Content.ReadFromJsonAsync<TDto>(cancellationToken);
  }

  /// <summary>
  /// Deletes a DTO by the key segments of the URL (e.g. "1/2").
  /// </summary>
  /// <param name="key">Key segments.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the request succeeded.</returns>
  protected async Task<bool> DeleteByKeyAsync(string key, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.HttpClient.DeleteAsync($"{this.UrlSegment}/{key}", cancellationToken);

    return response.IsSuccessStatusCode;
  }

  // The value of the "include" parameter: the comma-separated property paths (e.g. "properties.fileValue,class").
  private static string GetInclude(IEnumerable<Inclusion<TDto>>? inclusions)
  {
    return inclusions == null ? string.Empty : string.Join(',', inclusions.Select(i => i.PropertyPath.ToLowerInvariant()));
  }
}
