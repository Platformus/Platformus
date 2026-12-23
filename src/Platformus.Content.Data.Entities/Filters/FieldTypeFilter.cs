// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for field types. Only the conditions that are set are applied.
/// </summary>
public class FieldTypeFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public StringFilter? Id { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by the C# class name of the validator.
  /// </summary>
  public StringFilter? ValidatorCSharpClassName { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by fields (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<FieldFilter>? Fields { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FieldTypeFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FieldTypeFilter(StringFilter? id = null, StringFilter? name = null, StringFilter? validatorCSharpClassName = null, IntegerFilter? position = null, EnumerableFilter<FieldFilter>? fields = null)
  {
    this.Id = id;
    this.Name = name;
    this.ValidatorCSharpClassName = validatorCSharpClassName;
    this.Position = position;
    this.Fields = fields;
  }
}
