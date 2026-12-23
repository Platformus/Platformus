// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Admin.Services.Abstractions;

/// <summary>
/// Creates filters from the query parameters of the current URL.
/// </summary>
public interface IFilterMapper
{
  /// <summary>
  /// Creates a filter from the query parameters of the current URL (e.g. "name.contains=abc" sets
  /// <c>Name.Contains</c>).
  /// Unknown parameters and the values that can't be parsed are ignored.
  /// </summary>
  /// <typeparam name="T">Filter type.</typeparam>
  /// <returns>Filter.</returns>
  T Map<T>() where T : class, IFilter, new();
}
