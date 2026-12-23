// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// User who logs in with credentials and gets permissions through roles.
/// </summary>
[Magicalized("/api/v1/users")]
[AuthorizedOnly($"{nameof(User)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(User)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(User)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(User)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(User)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class User : IDto<Domain.Models.User>
{
  /// <summary>
  /// User ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Creation time (UTC).
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// Credentials the user logs in with.
  /// </summary>
  public IEnumerable<Credential>? Credentials { get; set; }

  /// <summary>
  /// Roles assigned to the user.
  /// </summary>
  public IEnumerable<UserRole>? UserRoles { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public User() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public User(Domain.Models.User userModel)
  {
    this.Id = userModel.Id;
    this.Name = userModel.Name;
    this.Created = userModel.Created;
    this.Credentials = userModel.Credentials?.Select(c => new Credential(c)).ToList();
    this.UserRoles = userModel.UserRoles?.Select(ur => new UserRole(ur)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.User ToModel()
  {
    return new Domain.Models.User {
      Id = this.Id,
      Name = this.Name,
      Created = this.Created
    };
  }
}
