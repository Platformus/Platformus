// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// List of items with the paging info.
/// </summary>
/// <typeparam name="T">Item type.</typeparam>
public class PagedList<T> : List<T>, IPagedEnumerable<T>
{
  /// <inheritdoc/>
  public int TotalCount { get; set; }

  /// <inheritdoc/>
  public int Offset { get; }

  /// <inheritdoc/>
  public int Limit { get; }

  /// <summary>
  /// Creates a page.
  /// </summary>
  /// <param name="items">Items of the page.</param>
  /// <param name="totalCount">Total number of items on all the pages.</param>
  /// <param name="offset">Number of items before this page.</param>
  /// <param name="limit">Page size.</param>
  public PagedList(IEnumerable<T> items, int totalCount, int offset, int limit) : base(items)
  {
    this.TotalCount = totalCount;
    this.Offset = offset;
    this.Limit = limit;
  }

  /// <summary>
  /// Creates a page of the items of an API response, with the paging info from its headers (0 if a header is missing).
  /// </summary>
  /// <param name="items">Items of the response.</param>
  /// <param name="response">
  /// API response with the "Paging-Total-Count", "Paging-Offset", and "Paging-Limit" headers.
  /// </param>
  /// <returns>Page.</returns>
  public static PagedList<T> Create(IEnumerable<T> items, HttpResponseMessage response)
  {
    return new PagedList<T>(items, GetHeader(response, "Paging-Total-Count"), GetHeader(response, "Paging-Offset"), GetHeader(response, "Paging-Limit"));
  }

  private static int GetHeader(HttpResponseMessage response, string name)
  {
    return response.Headers.TryGetValues(name, out IEnumerable<string>? values) && int.TryParse(values.FirstOrDefault(), CultureInfo.InvariantCulture, out int value) ? value : 0;
  }
}
