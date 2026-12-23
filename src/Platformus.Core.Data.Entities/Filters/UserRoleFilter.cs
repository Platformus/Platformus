// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for roles assigned to users. Only the conditions that are set are applied.
/// </summary>
public class UserRoleFilter : IFilter
{
  /// <summary>
  /// Filters by user.
  /// </summary>
  public UserFilter? User { get; set; }

  /// <summary>
  /// Filters by role.
  /// </summary>
  public RoleFilter? Role { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public UserRoleFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public UserRoleFilter(UserFilter? user = null, RoleFilter? role = null)
  {
    this.User = user;
    this.Role = role;
  }
}
