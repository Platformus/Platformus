// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Refresh token parameters, the "RefreshTokens" configuration section.
/// </summary>
public class RefreshTokenOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "RefreshTokens";

  /// <summary>
  /// Token lifetime in minutes, 30 days by default.
  /// As each use issues a new token, it's also how long a user stays logged in without activity.
  /// </summary>
  public int Expires { get; set; } = 30 * 24 * 60;

  /// <summary>
  /// How long in seconds a used token is still accepted, 30 by default (e.g. when several browser tabs refresh the
  /// tokens at the same time).
  /// </summary>
  public int ReuseInterval { get; set; } = 30;
}
