// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// User role that grants a set of permissions.
/// </summary>
public class Role : IEntity<int>
{
  /// <summary>
  /// Role ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Unique code (e.g. "Administrator").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Users the role is assigned to.
  /// </summary>
  public virtual ICollection<UserRole>? UserRoles { get; set; }

  /// <summary>
  /// Permissions granted to the role.
  /// </summary>
  public virtual ICollection<RolePermission>? RolePermissions { get; set; }
}
