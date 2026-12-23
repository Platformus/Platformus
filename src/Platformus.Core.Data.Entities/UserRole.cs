// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Role assigned to a user.
/// </summary>
public class UserRole : IEntity<int, int>
{
  /// <summary>
  /// ID of the user.
  /// </summary>
  public int UserId { get; set; }

  /// <summary>
  /// ID of the assigned role.
  /// </summary>
  public int RoleId { get; set; }

  /// <summary>
  /// User the role is assigned to.
  /// </summary>
  public virtual User? User { get; set; }

  /// <summary>
  /// Role assigned to the user.
  /// </summary>
  public virtual Role? Role { get; set; }
}
