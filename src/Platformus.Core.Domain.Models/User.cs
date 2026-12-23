// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// User who logs in with credentials and gets permissions through roles.
/// </summary>
public class User : IModel<Data.Entities.User, UserFilter>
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
  /// Creates an empty model.
  /// </summary>
  public User() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public User(Data.Entities.User userEntity) : this(userEntity, mapCredentials: true, mapUserRoles: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public User(Data.Entities.User userEntity, bool mapCredentials = true, bool mapUserRoles = true)
  {
    this.Id = userEntity.Id;
    this.Name = userEntity.Name;
    this.Created = userEntity.Created;
    this.Credentials = mapCredentials ? userEntity.Credentials?.Select(c => new Credential(c, mapUser: false)).ToList() : null;
    this.UserRoles = mapUserRoles ? userEntity.UserRoles?.Select(ur => new UserRole(ur, mapUser: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.User ToEntity()
  {
    return new Data.Entities.User {
      Id = this.Id,
      Name = this.Name!,
      Created = this.Created
    };
  }
}
