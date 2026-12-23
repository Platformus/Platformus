// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for permissions granted to roles. Only the conditions that are set are applied.
/// </summary>
public class RolePermissionFilter : IFilter
{
  /// <summary>
  /// Filters by role.
  /// </summary>
  public RoleFilter? Role { get; set; }

  /// <summary>
  /// Filters by permission.
  /// </summary>
  public PermissionFilter? Permission { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public RolePermissionFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public RolePermissionFilter(RoleFilter? role = null, PermissionFilter? permission = null)
  {
    this.Role = role;
    this.Permission = permission;
  }
}
