// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Role assigned to a user.
/// </summary>
public class UserRole : IModel<Data.Entities.UserRole, UserRoleFilter>
{
  /// <summary>
  /// User the role is assigned to.
  /// </summary>
  public User? User { get; set; }

  /// <summary>
  /// Role assigned to the user.
  /// </summary>
  public Role? Role { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public UserRole() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public UserRole(Data.Entities.UserRole userRoleEntity) : this(userRoleEntity, mapUser: true, mapRole: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public UserRole(Data.Entities.UserRole userRoleEntity, bool mapUser = true, bool mapRole = true)
  {
    this.User = mapUser ? userRoleEntity.User == null ? new User { Id = userRoleEntity.UserId } : new User(userRoleEntity.User, mapUserRoles: false) : null;
    this.Role = mapRole ? userRoleEntity.Role == null ? new Role { Id = userRoleEntity.RoleId } : new Role(userRoleEntity.Role, mapUserRoles: false) : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.UserRole ToEntity()
  {
    return new Data.Entities.UserRole {
      UserId = this.User?.Id ?? 0,
      RoleId = this.Role?.Id ?? 0
    };
  }
}
