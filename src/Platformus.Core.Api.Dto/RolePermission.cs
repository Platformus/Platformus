// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Permission granted to a role.
/// </summary>
[Magicalized("/api/v1/role-permissions")]
[AuthorizedOnly($"{nameof(RolePermission)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(RolePermission)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(RolePermission)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(RolePermission)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(RolePermission)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class RolePermission : IDto<Domain.Models.RolePermission>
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
  /// Creates an empty DTO.
  /// </summary>
  public RolePermission() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public RolePermission(Domain.Models.RolePermission rolePermissionModel)
  {
    this.Role = rolePermissionModel.Role == null ? null : new Role(rolePermissionModel.Role);
    this.Permission = rolePermissionModel.Permission == null ? null : new Permission(rolePermissionModel.Permission);
  }

  /// <inheritdoc/>
  public Domain.Models.RolePermission ToModel()
  {
    return new Domain.Models.RolePermission {
      Role = this.Role?.ToModel(),
      Permission = this.Permission?.ToModel()
    };
  }
}
