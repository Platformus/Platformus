// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for members. Only the conditions that are set are applied.
/// </summary>
public class MemberFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by class.
  /// </summary>
  public ClassFilter? Class { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by member type ID.
  /// </summary>
  public StringFilter? MemberTypeId { get; set; }

  /// <summary>
  /// Filters by whether the member is localizable.
  /// </summary>
  public BooleanFilter? IsLocalizable { get; set; }

  /// <summary>
  /// Filters by whether the member is the title.
  /// </summary>
  public BooleanFilter? IsTitle { get; set; }

  /// <summary>
  /// Filters by whether the member is shown in the list.
  /// </summary>
  public BooleanFilter? IsShownInList { get; set; }

  /// <summary>
  /// Filters by whether the member is filterable.
  /// </summary>
  public BooleanFilter? IsFilterable { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public MemberFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public MemberFilter(IntegerFilter? id = null, ClassFilter? @class = null, StringFilter? name = null, StringFilter? code = null, StringFilter? memberTypeId = null, BooleanFilter? isLocalizable = null, BooleanFilter? isTitle = null, BooleanFilter? isShownInList = null, BooleanFilter? isFilterable = null, IntegerFilter? position = null)
  {
    this.Id = id;
    this.Class = @class;
    this.Name = name;
    this.Code = code;
    this.MemberTypeId = memberTypeId;
    this.IsLocalizable = isLocalizable;
    this.IsTitle = isTitle;
    this.IsShownInList = isShownInList;
    this.IsFilterable = isFilterable;
    this.Position = position;
  }
}
