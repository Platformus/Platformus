// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Page of items with the paging info.
/// </summary>
/// <typeparam name="T">Item type.</typeparam>
public interface IPagedEnumerable<T> : IEnumerable<T>
{
  /// <summary>
  /// Total number of items on all the pages.
  /// </summary>
  int TotalCount { get; }

  /// <summary>
  /// Number of items before this page.
  /// </summary>
  int Offset { get; }

  /// <summary>
  /// Page size.
  /// </summary>
  int Limit { get; }

  /// <summary>
  /// Number of this page, starting from 1.
  /// </summary>
  int ActivePageNumber => this.Offset / this.Limit + 1;

  /// <summary>
  /// Total number of pages.
  /// </summary>
  int TotalPages => (int)Math.Ceiling((double)this.TotalCount / this.Limit);
}
