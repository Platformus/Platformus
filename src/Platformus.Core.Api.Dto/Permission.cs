// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Permission to view or manage a part of the admin panel and API. Users get permissions through their roles.
/// </summary>
[Magicalized("/api/v1/permissions", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Permission)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
public class Permission : IDto<Domain.Models.Permission>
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
  /// Creates an empty DTO.
  /// </summary>
  public Permission() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Permission(Domain.Models.Permission permissionModel)
  {
    this.Id = permissionModel.Id;
    this.Name = permissionModel.Name;
    this.Code = permissionModel.Code;
    this.Position = permissionModel.Position;
    this.RolePermissions = permissionModel.RolePermissions?.Select(rp => new RolePermission(rp)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.Permission ToModel()
  {
    return new Domain.Models.Permission {
      Id = this.Id,
      Name = this.Name,
      Code = this.Code,
      Position = this.Position
    };
  }
}
