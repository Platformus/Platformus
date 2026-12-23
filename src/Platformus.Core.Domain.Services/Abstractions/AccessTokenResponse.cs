// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Issued access token with a refresh token to get the next one.
/// </summary>
public class AccessTokenResponse
{
  /// <summary>
  /// Access token (JWT).
  /// </summary>
  public required string AccessToken { get; init; }

  /// <summary>
  /// Refresh token. It can be used once.
  /// </summary>
  public required string RefreshToken { get; init; }
}
