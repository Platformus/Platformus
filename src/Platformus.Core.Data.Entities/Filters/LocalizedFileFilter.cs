// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for file localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedFileFilter : IFilter
{
  /// <summary>
  /// Filters by file.
  /// </summary>
  public FileFilter? File { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Filters by alternative text.
  /// </summary>
  public StringFilter? Alt { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedFileFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedFileFilter(FileFilter? file = null, CultureFilter? culture = null, StringFilter? alt = null)
  {
    this.File = file;
    this.Culture = culture;
    this.Alt = alt;
  }
}
