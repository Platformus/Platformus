// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Refresh token issued to a user. It can be exchanged once for new access and refresh tokens.
/// </summary>
public class RefreshToken : IEntity<string>
{
  /// <summary>
  /// Hash of the token (the token itself isn't stored).
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// ID of the user the token is issued to.
  /// </summary>
  public int UserId { get; set; }

  /// <summary>
  /// Issue time (UTC). The token expires after the configured period.
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// Time the token was used (UTC), or <c>null</c> if it's unused.
  /// Reusing a used token later is treated as theft and revokes all the user's tokens.
  /// </summary>
  public DateTime? Used { get; set; }

  /// <summary>
  /// User the token is issued to.
  /// </summary>
  public virtual User? User { get; set; }
}
