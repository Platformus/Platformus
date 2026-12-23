// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for fields. Only the conditions that are set are applied.
/// </summary>
public class FieldFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by form.
  /// </summary>
  public FormFilter? Form { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by field type.
  /// </summary>
  public FieldTypeFilter? FieldType { get; set; }

  /// <summary>
  /// Filters by whether the field is required.
  /// </summary>
  public BooleanFilter? IsRequired { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by localized fields (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<LocalizedFieldFilter>? LocalizedFields { get; set; }

  /// <summary>
  /// Filters by field options (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<FieldOptionFilter>? FieldOptions { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FieldFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FieldFilter(IntegerFilter? id = null, FormFilter? form = null, StringFilter? code = null, FieldTypeFilter? fieldType = null, BooleanFilter? isRequired = null, IntegerFilter? position = null, EnumerableFilter<LocalizedFieldFilter>? localizedFields = null, EnumerableFilter<FieldOptionFilter>? fieldOptions = null)
  {
    this.Id = id;
    this.Form = form;
    this.Code = code;
    this.FieldType = fieldType;
    this.IsRequired = isRequired;
    this.Position = position;
    this.LocalizedFields = localizedFields;
    this.FieldOptions = fieldOptions;
  }
}
