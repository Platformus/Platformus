// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// User role that grants a set of permissions.
/// </summary>
public class Role : IModel<Data.Entities.Role, RoleFilter>
{
  /// <summary>
  /// Role ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code (e.g. "Administrator").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Sort order. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Users the role is assigned to.
  /// </summary>
  public IEnumerable<UserRole>? UserRoles { get; set; }

  /// <summary>
  /// Permissions granted to the role.
  /// </summary>
  public IEnumerable<RolePermission>? RolePermissions { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Role() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Role(Data.Entities.Role roleEntity) : this(roleEntity, mapUserRoles: true, mapRolePermissions: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Role(Data.Entities.Role roleEntity, bool mapUserRoles = true, bool mapRolePermissions = true)
  {
    this.Id = roleEntity.Id;
    this.Name = roleEntity.Name;
    this.Code = roleEntity.Code;
    this.Position = roleEntity.Position;
    this.UserRoles = mapUserRoles ? roleEntity.UserRoles?.Select(ur => new UserRole(ur, mapRole: false)).ToList() : null;
    this.RolePermissions = mapRolePermissions ? roleEntity.RolePermissions?.Select(rp => new RolePermission(rp, mapRole: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.Role ToEntity()
  {
    return new Data.Entities.Role {
      Id = this.Id,
      Name = this.Name!,
      Code = this.Code!,
      Position = this.Position ?? 0
    };
  }
}
