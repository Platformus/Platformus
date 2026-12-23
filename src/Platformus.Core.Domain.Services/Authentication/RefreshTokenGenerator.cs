// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Generates 256-bit cryptographically random refresh tokens as Base64 strings.
/// </summary>
public class RefreshTokenGenerator : IRefreshTokenGenerator
{
  /// <inheritdoc/>
  public string Generate()
  {
    byte[] randomNumber = new byte[32];

    using RandomNumberGenerator generator = RandomNumberGenerator.Create();
    generator.GetBytes(randomNumber);
    return Convert.ToBase64String(randomNumber);
  }
}
