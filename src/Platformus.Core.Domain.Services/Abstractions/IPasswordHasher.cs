// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Hashes and verifies passwords.
/// </summary>
public interface IPasswordHasher
{
  /// <summary>
  /// Hashes the password with a new random salt.
  /// </summary>
  /// <param name="password">Password to hash.</param>
  /// <returns>Hash with everything needed to verify the password (algorithm parameters and salt).</returns>
  string Hash(string password);

  /// <summary>
  /// Verifies the password against a hash created by <see cref="Hash"/>.
  /// </summary>
  /// <param name="password">Password to verify.</param>
  /// <param name="hash">Stored hash.</param>
  /// <returns><c>true</c> if the password matches. <c>false</c> otherwise, including a malformed hash.</returns>
  bool Verify(string password, string hash);
}
