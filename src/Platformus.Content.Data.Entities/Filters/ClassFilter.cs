// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for classes. Only the conditions that are set are applied.
/// </summary>
public class ClassFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by whether the class is a singleton.
  /// </summary>
  public BooleanFilter? IsSingleton { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by plural name.
  /// </summary>
  public StringFilter? PluralName { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by slug.
  /// </summary>
  public StringFilter? Slug { get; set; }

  /// <summary>
  /// Filters by whether the class is shown in the menu.
  /// </summary>
  public BooleanFilter? IsShownInMenu { get; set; }

  /// <summary>
  /// Filters by members (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<MemberFilter>? Members { get; set; }

  /// <summary>
  /// Filters by API methods (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<ClassApiMethodFilter>? ApiMethods { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public ClassFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public ClassFilter(IntegerFilter? id = null, BooleanFilter? isSingleton = null, StringFilter? name = null, StringFilter? pluralName = null, StringFilter? code = null, StringFilter? slug = null, BooleanFilter? isShownInMenu = null, EnumerableFilter<MemberFilter>? members = null, EnumerableFilter<ClassApiMethodFilter>? apiMethods = null)
  {
    this.Id = id;
    this.IsSingleton = isSingleton;
    this.Name = name;
    this.PluralName = pluralName;
    this.Code = code;
    this.Slug = slug;
    this.IsShownInMenu = isShownInMenu;
    this.Members = members;
    this.ApiMethods = apiMethods;
  }
}
