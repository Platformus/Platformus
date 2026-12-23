// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters.Raw;

/// <summary>
/// Filter for properties. Only the conditions that are set are applied.
/// </summary>
public class PropertyFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by object.
  /// </summary>
  public ObjectFilter? Object { get; set; }

  /// <summary>
  /// Filters by member.
  /// </summary>
  public MemberFilter? Member { get; set; }

  /// <summary>
  /// Filters by decimal value.
  /// </summary>
  public DecimalFilter? DecimalValue { get; set; }

  /// <summary>
  /// Filters by string value.
  /// </summary>
  public StringFilter? StringValue { get; set; }

  /// <summary>
  /// Filters by date-time value.
  /// </summary>
  public DateTimeFilter? DateTimeValue { get; set; }

  /// <summary>
  /// Filters by related object.
  /// </summary>
  public ObjectFilter? ObjectValue { get; set; }

  /// <summary>
  /// Filters by file.
  /// </summary>
  public FileFilter? FileValue { get; set; }

  /// <summary>
  /// Filters by localized properties (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<LocalizedPropertyFilter>? LocalizedProperties { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public PropertyFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public PropertyFilter(IntegerFilter? id = null, ObjectFilter? @object = null, MemberFilter? member = null, DecimalFilter? decimalValue = null, StringFilter? stringValue = null, DateTimeFilter? dateTimeValue = null, ObjectFilter? objectValue = null, FileFilter? fileValue = null, EnumerableFilter<LocalizedPropertyFilter>? localizedProperties = null)
  {
    this.Id = id;
    this.Object = @object;
    this.Member = member;
    this.DecimalValue = decimalValue;
    this.StringValue = stringValue;
    this.DateTimeValue = dateTimeValue;
    this.ObjectValue = objectValue;
    this.FileValue = fileValue;
    this.LocalizedProperties = localizedProperties;
  }
}
