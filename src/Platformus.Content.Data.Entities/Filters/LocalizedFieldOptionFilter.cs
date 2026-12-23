// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for field option localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedFieldOptionFilter : IFilter
{
  /// <summary>
  /// Filters by field option.
  /// </summary>
  public FieldOptionFilter? FieldOption { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Filters by value.
  /// </summary>
  public StringFilter? Value { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedFieldOptionFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedFieldOptionFilter(FieldOptionFilter? fieldOption = null, CultureFilter? culture = null, StringFilter? value = null)
  {
    this.FieldOption = fieldOption;
    this.Culture = culture;
    this.Value = value;
  }
}
