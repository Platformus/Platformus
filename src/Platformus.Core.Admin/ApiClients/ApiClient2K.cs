// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Core.Admin.ApiClients.Abstractions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Default <see cref="IApiClient2K{TKey1, TKey2, TDto, TFilter}"/> implementation (the common requests are in
/// <see cref="ApiClientBase{TDto, TFilter}"/>).
/// The key parts are the URL segments (e.g. "/api/v1/user-roles/1/2"). The members are virtual, so a derived client can
/// customize the requests.
/// </summary>
/// <typeparam name="TKey1">First key part type.</typeparam>
/// <typeparam name="TKey2">Second key part type.</typeparam>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public class ApiClient2K<TKey1, TKey2, TDto, TFilter> : ApiClientBase<TDto, TFilter>, IApiClient2K<TKey1, TKey2, TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// Creates a client of the route set by the <c>Magicalized</c> attribute of the DTO.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  public ApiClient2K(HttpClient httpClient) : base(httpClient) { }

  /// <summary>
  /// Creates a client of the given route.
  /// </summary>
  /// <param name="httpClient">API HTTP client.</param>
  /// <param name="urlSegment">API route (e.g. "/api/v1/users").</param>
  public ApiClient2K(HttpClient httpClient, string urlSegment) : base(httpClient, urlSegment) { }

  /// <inheritdoc/>
  public virtual Task<TDto?> GetByIdAsync(TKey1 id1, TKey2 id2, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default)
  {
    return this.GetByKeyAsync($"{id1}/{id2}", inclusions, cancellationToken);
  }

  /// <inheritdoc/>
  public virtual Task<bool> DeleteAsync(TKey1 id1, TKey2 id2, CancellationToken cancellationToken = default)
  {
    return this.DeleteByKeyAsync($"{id1}/{id2}", cancellationToken);
  }
}
