// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Role assigned to a user.
/// </summary>
[Magicalized("/api/v1/user-roles")]
[AuthorizedOnly($"{nameof(UserRole)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(UserRole)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(UserRole)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(UserRole)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(UserRole)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class UserRole : IDto<Domain.Models.UserRole>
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
  /// Creates an empty DTO.
  /// </summary>
  public UserRole() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public UserRole(Domain.Models.UserRole userRoleModel)
  {
    this.User = userRoleModel.User == null ? null : new User(userRoleModel.User);
    this.Role = userRoleModel.Role == null ? null : new Role(userRoleModel.Role);
  }

  /// <inheritdoc/>
  public Domain.Models.UserRole ToModel()
  {
    return new Domain.Models.UserRole {
      User = this.User?.ToModel(),
      Role = this.Role?.ToModel()
    };
  }
}
