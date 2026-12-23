// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for permissions. Only the conditions that are set are applied.
/// </summary>
public class PermissionFilter : IFilter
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
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by role permissions (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<RolePermissionFilter>? RolePermissions { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public PermissionFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public PermissionFilter(IntegerFilter? id = null, StringFilter? name = null, StringFilter? code = null, IntegerFilter? position = null, EnumerableFilter<RolePermissionFilter>? rolePermissions = null)
  {
    this.Id = id;
    this.Name = name;
    this.Code = code;
    this.Position = position;
    this.RolePermissions = rolePermissions;
  }
}
