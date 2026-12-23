// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Request to issue an access token, either by credentials or by a refresh token.
/// </summary>
public class AccessTokenRequest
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
  /// Refresh token to issue an access token without credentials.
  /// </summary>
  public string? RefreshToken { get; set; }
}
