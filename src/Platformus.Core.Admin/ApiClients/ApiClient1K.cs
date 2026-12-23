// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using System.Net.Http.Headers;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Extensions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Default <see cref="IApiClient1K{TKey, TDto, TFilter}"/> implementation (the common requests are in
/// <see cref="ApiClientBase{TDto, TFilter}"/>).
/// The members are virtual, so a derived client can customize the requests.
/// </summary>
/// <typeparam name="TKey">Key type.</typeparam>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public class ApiClient1K<TKey, TDto, TFilter> : ApiClientBase<TDto, TFilter>, IApiClient1K<TKey, TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// Creates a client of the route set by the <c>Magicalized</c> attribute of the DTO.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  public ApiClient1K(HttpClient httpClient) : base(httpClient) { }

  /// <summary>
  /// Creates a client of the given route.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  /// <param name="urlSegment">API route (e.g. "/api/v1/users").</param>
  public ApiClient1K(HttpClient httpClient, string urlSegment) : base(httpClient, urlSegment) { }

  /// <inheritdoc/>
  public virtual Task<TDto?> GetByIdAsync(TKey id, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default)
  {
    return this.GetByKeyAsync($"{id}", inclusions, cancellationToken);
  }

  /// <inheritdoc/>
  public virtual async Task<bool> PatchAsync<TValue>(TKey id, Expression<Func<TDto, TValue>> property, TValue value, CancellationToken cancellationToken = default)
  {
    object[] operations = [new { op = "replace", path = "/" + property.GetPropertyPath().Replace('.', '/'), value }];

    using HttpRequestMessage request = new HttpRequestMessage(System.Net.Http.HttpMethod.Patch, $"{this.UrlSegment}/{id}") {
      Content = JsonContent.Create(operations, mediaType: new MediaTypeHeaderValue("application/json-patch+json"))
    };

    HttpResponseMessage response = await this.HttpClient.SendAsync(request, cancellationToken);

    return response.IsSuccessStatusCode;
  }

  /// <inheritdoc/>
  public virtual Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default)
  {
    return this.DeleteByKeyAsync($"{id}", cancellationToken);
  }
}
