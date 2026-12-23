// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Permission granted to a role.
/// </summary>
public class RolePermission : IModel<Data.Entities.RolePermission, RolePermissionFilter>
{
  /// <summary>
  /// Role the permission is granted to.
  /// </summary>
  public Role? Role { get; set; }

  /// <summary>
  /// Permission granted to the role.
  /// </summary>
  public Permission? Permission { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public RolePermission() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public RolePermission(Data.Entities.RolePermission rolePermissionEntity) : this(rolePermissionEntity, mapRole: true, mapPermission: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public RolePermission(Data.Entities.RolePermission rolePermissionEntity, bool mapRole = true, bool mapPermission = true)
  {
    this.Role = mapRole ? rolePermissionEntity.Role == null ? new Role { Id = rolePermissionEntity.RoleId } : new Role(rolePermissionEntity.Role, mapRolePermissions: false) : null;
    this.Permission = rolePermissionEntity.Permission == null ? new Permission { Id = rolePermissionEntity.PermissionId } : new Permission(rolePermissionEntity.Permission, mapRolePermissions: false);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.RolePermission ToEntity()
  {
    return new Data.Entities.RolePermission {
      RoleId = this.Role?.Id ?? 0,
      PermissionId = this.Permission?.Id ?? 0
    };
  }
}
