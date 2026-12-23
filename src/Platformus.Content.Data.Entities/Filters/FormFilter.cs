// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for forms. Only the conditions that are set are applied.
/// </summary>
public class FormFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by fields (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<FieldFilter>? Fields { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FormFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FormFilter(IntegerFilter? id = null, StringFilter? name = null, StringFilter? code = null, EnumerableFilter<FieldFilter>? fields = null)
  {
    this.Id = id;
    this.Name = name;
    this.Code = code;
    this.Fields = fields;
  }
}
