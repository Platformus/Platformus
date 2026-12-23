// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Generates refresh tokens.
/// </summary>
public interface IRefreshTokenGenerator
{
  /// <summary>
  /// Generates a new cryptographically random token.
  /// </summary>
  /// <returns>Token.</returns>
  string Generate();
}
