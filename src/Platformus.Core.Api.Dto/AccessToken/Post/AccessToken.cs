// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;

namespace Platformus.Core.Api.Dto.AccessToken.Post;

/// <summary>
/// Request to issue an access token, either by credentials or by a refresh token. Also used to revoke a refresh token.
/// </summary>
public class AccessToken : IDto
{
  /// <summary>
  /// Credential identifier (e.g. email).
  /// </summary>
  public string? Identifier { get; set; }

  /// <summary>
  /// Credential secret (e.g. password).
  /// </summary>
  public string? Secret { get; set; }

  /// <summary>
  /// Extra credential data, if the login method needs it.
  /// </summary>
  public string? Extra { get; set; }

  /// <summary>
  /// Refresh token to exchange for a new access token or to revoke.
  /// </summary>
  public string? RefreshToken { get; set; }
}
