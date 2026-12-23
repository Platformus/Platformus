// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Admin.ApiClients.Abstractions;

/// <summary>
/// Client of a Magicalizer API endpoint for the DTOs with a single-property key.
/// Failed requests return <c>null</c> or <c>false</c>, the errors are shown by <see cref="Services.ApiErrorHandler"/>.
/// </summary>
/// <typeparam name="TKey">Key type.</typeparam>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public interface IApiClient1K<TKey, TDto, TFilter> : IApiClient<TDto, TFilter>
  where TDto : class, IDto
  where TFilter : class, IFilter
{
  /// <summary>
  /// Gets a DTO by key.
  /// </summary>
  /// <param name="id">Key.</param>
  /// <param name="inclusions">Related objects to include.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>DTO, or <c>null</c> if it doesn't exist or the request failed.</returns>
  Task<TDto?> GetByIdAsync(TKey id, IEnumerable<Inclusion<TDto>>? inclusions = null, CancellationToken cancellationToken = default);

  /// <summary>
  /// Replaces a single property value using JSON Patch.
  /// </summary>
  /// <typeparam name="TValue">Property type.</typeparam>
  /// <param name="id">Key.</param>
  /// <param name="property">Property to replace, can be nested (e.g. <c>d => d.Parent.Id</c>).</param>
  /// <param name="value">New value.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the request succeeded.</returns>
  Task<bool> PatchAsync<TValue>(TKey id, Expression<Func<TDto, TValue>> property, TValue value, CancellationToken cancellationToken = default);

  /// <summary>
  /// Deletes a DTO by key.
  /// </summary>
  /// <param name="id">Key.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the request succeeded.</returns>
  Task<bool> DeleteAsync(TKey id, CancellationToken cancellationToken = default);
}
