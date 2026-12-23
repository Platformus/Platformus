// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for field localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedFieldFilter : IFilter
{
  /// <summary>
  /// Filters by field.
  /// </summary>
  public FieldFilter? Field { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedFieldFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedFieldFilter(FieldFilter? field = null, CultureFilter? culture = null, StringFilter? name = null)
  {
    this.Field = field;
    this.Culture = culture;
    this.Name = name;
  }
}
