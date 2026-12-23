// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;

namespace Platformus.Core.Api.Dto.AccessToken.Get;

/// <summary>
/// Issued access token with its refresh token.
/// </summary>
public class AccessToken : IDto
{
  /// <summary>
  /// Access token to send with API requests.
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Refresh token to get a new access token when this one expires. It can be used once.
  /// </summary>
  public string? RefreshToken { get; set; }
}
