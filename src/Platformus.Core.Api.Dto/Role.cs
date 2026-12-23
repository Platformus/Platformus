// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// User role that grants a set of permissions.
/// </summary>
[Magicalized("/api/v1/roles")]
[AuthorizedOnly($"{nameof(Role)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Role)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Role)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Role)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Role)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Role : IDto<Domain.Models.Role>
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
  /// Creates an empty DTO.
  /// </summary>
  public Role() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Role(Domain.Models.Role roleModel)
  {
    this.Id = roleModel.Id;
    this.Name = roleModel.Name;
    this.Code = roleModel.Code;
    this.Position = roleModel.Position;
    this.UserRoles = roleModel.UserRoles?.Select(ur => new UserRole(ur)).ToList();
    this.RolePermissions = roleModel.RolePermissions?.Select(rp => new RolePermission(rp)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.Role ToModel()
  {
    return new Domain.Models.Role {
      Id = this.Id,
      Name = this.Name,
      Code = this.Code,
      Position = this.Position
    };
  }
}
