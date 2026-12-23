// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Permission to view or manage a part of the admin panel and API. Users get permissions through their roles.
/// </summary>
public class Permission : IModel<Data.Entities.Permission, PermissionFilter>
{
  /// <summary>
  /// Permission ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code checked by authorization (e.g. "Access.View").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Sort order.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Roles the permission is granted to.
  /// </summary>
  public IEnumerable<RolePermission>? RolePermissions { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Permission() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Permission(Data.Entities.Permission permissionEntity) : this(permissionEntity, mapRolePermissions: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Permission(Data.Entities.Permission permissionEntity, bool mapRolePermissions = true)
  {
    this.Id = permissionEntity.Id;
    this.Name = permissionEntity.Name;
    this.Code = permissionEntity.Code;
    this.Position = permissionEntity.Position;
    this.RolePermissions = mapRolePermissions ? permissionEntity.RolePermissions?.Select(rp => new RolePermission(rp, mapPermission: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.Permission ToEntity()
  {
    return new Data.Entities.Permission {
      Id = this.Id,
      Name = this.Name!,
      Code = this.Code!,
      Position = this.Position ?? 0
    };
  }
}
