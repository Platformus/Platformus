// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Admin.ApiClients.Abstractions;

/// <summary>
/// Client of a Magicalizer API endpoint for the DTOs with a two-property key.
/// Failed requests return <c>null</c> or <c>false</c>, the errors are shown by <see cref="Services.ApiErrorHandler"/>.
/// </summary>
/// <typeparam name="TKey1">First key part type.</typeparam>
/// <typeparam name="TKey2">Second key part type.</typeparam>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public interface IApiClient2K<TKey1, TKey2, TDto, TFilter> : IApiClient<TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// Gets a DTO by key.
  /// </summary>
  /// <param name="id1">First key part.</param>
  /// <param name="id2">Second key part.</param>
  /// <param name="inclusions">Related objects to include.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>DTO, or <c>null</c> if it doesn't exist or the request failed.</returns>
  Task<TDto?> GetByIdAsync(TKey1 id1, TKey2 id2, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default);

  /// <summary>
  /// Deletes a DTO by key.
  /// </summary>
  /// <param name="id1">First key part.</param>
  /// <param name="id2">Second key part.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the request succeeded.</returns>
  Task<bool> DeleteAsync(TKey1 id1, TKey2 id2, CancellationToken cancellationToken = default);
}
