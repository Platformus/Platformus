// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// User who logs in with credentials and gets permissions through roles.
/// </summary>
public class User : IEntity<int>
{
  /// <summary>
  /// User ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Creation time (UTC).
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// Credentials the user logs in with.
  /// </summary>
  public virtual ICollection<Credential>? Credentials { get; set; }

  /// <summary>
  /// Roles assigned to the user.
  /// </summary>
  public virtual ICollection<UserRole>? UserRoles { get; set; }
}
