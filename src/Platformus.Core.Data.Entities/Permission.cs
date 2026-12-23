// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Permission to view or manage a part of the admin panel and API. Users get permissions through their roles.
/// </summary>
public class Permission : IEntity<int>
{
  /// <summary>
  /// Permission ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Unique code checked by authorization (e.g. "Access.View").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Roles the permission is granted to.
  /// </summary>
  public virtual ICollection<RolePermission>? RolePermissions { get; set; }
}
