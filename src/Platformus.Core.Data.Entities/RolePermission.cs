// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Permission granted to a role.
/// </summary>
public class RolePermission : IEntity<int, int>
{
  /// <summary>
  /// ID of the role.
  /// </summary>
  public int RoleId { get; set; }

  /// <summary>
  /// ID of the granted permission.
  /// </summary>
  public int PermissionId { get; set; }

  /// <summary>
  /// Role the permission is granted to.
  /// </summary>
  public virtual Role? Role { get; set; }

  /// <summary>
  /// Permission granted to the role.
  /// </summary>
  public virtual Permission? Permission { get; set; }
}
