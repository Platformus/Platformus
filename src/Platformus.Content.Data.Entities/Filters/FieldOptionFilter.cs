// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for field options. Only the conditions that are set are applied.
/// </summary>
public class FieldOptionFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by field.
  /// </summary>
  public FieldFilter? Field { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by localized field options (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<LocalizedFieldOptionFilter>? LocalizedFieldOptions { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FieldOptionFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FieldOptionFilter(IntegerFilter? id = null, FieldFilter? field = null, IntegerFilter? position = null, EnumerableFilter<LocalizedFieldOptionFilter>? localizedFieldOptions = null)
  {
    this.Id = id;
    this.Field = field;
    this.Position = position;
    this.LocalizedFieldOptions = localizedFieldOptions;
  }
}
