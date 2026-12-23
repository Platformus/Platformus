// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Admin.ApiClients.Abstractions;

/// <summary>
/// Client of a Magicalizer API endpoint: the requests that don't depend on the key.
/// The ones that do are added by <see cref="IApiClient1K{TKey, TDto, TFilter}"/> and
/// <see cref="IApiClient2K{TKey1, TKey2, TDto, TFilter}"/>.
/// Failed requests return <c>null</c> or <c>false</c>, the errors are shown by <see cref="Services.ApiErrorHandler"/>.
/// </summary>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public interface IApiClient<TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// Gets a page of DTOs.
  /// </summary>
  /// <param name="filter">Filter, sent as query parameters.</param>
  /// <param name="sort">Comma-separated property paths, prefixed with "-" for descending order.</param>
  /// <param name="offset">Number of DTOs to skip, 0 by default.</param>
  /// <param name="limit">Page size, 10 by default.</param>
  /// <param name="inclusions">Related objects to include.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>DTOs with the paging info, or <c>null</c> if the request failed.</returns>
  Task<IPagedEnumerable<TDto>?> GetAllAsync(TFilter? filter = null, string? sort = null, int? offset = null, int? limit = null, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default);

  /// <summary>
  /// Creates a DTO.
  /// </summary>
  /// <param name="dto">DTO to create.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Result with the created DTO, or a failed one (the validation errors are shown by the error handler).</returns>
  Task<ApiResult<TDto>> PostAsync(TDto dto, CancellationToken cancellationToken = default);

  /// <summary>
  /// Updates a DTO.
  /// </summary>
  /// <param name="dto">DTO to update.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Result with the given DTO (the API may return no content), or a failed one (the validation errors are shown by the
  /// error handler).
  /// </returns>
  Task<ApiResult<TDto>> PutAsync(TDto dto, CancellationToken cancellationToken = default);
}
