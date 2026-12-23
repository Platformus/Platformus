// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Platformus.Core.Domain.Services.Abstractions;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Hashes passwords with PBKDF2 (HMAC-SHA256).
/// The hash is stored as "PBKDF2-SHA256:{iterations}:{salt}:{hash}", so the iteration count can be increased later: old
/// hashes are still verified with their own iteration count.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
  private const string Algorithm = "PBKDF2-SHA256";

  // Iteration count recommended by OWASP for PBKDF2 with HMAC-SHA256.
  private const int Iterations = 600000;

  private const int SaltSize = 128 / 8;
  private const int HashSize = 256 / 8;

  /// <inheritdoc/>
  public string Hash(string password)
  {
    byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
    byte[] hash = Derive(password, salt, Iterations, HashSize);

    return string.Join(':', Algorithm, Iterations.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salt), Convert.ToBase64String(hash));
  }

  /// <inheritdoc/>
  public bool Verify(string password, string hash)
  {
    string[] parts = hash.Split(':');

    if (parts.Length != 4 || parts[0] != Algorithm || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int iterations) || iterations <= 0)
      return false;

    byte[] salt;
    byte[] expectedHash;

    try
    {
      salt = Convert.FromBase64String(parts[2]);
      expectedHash = Convert.FromBase64String(parts[3]);
    }

    catch (FormatException)
    {
      return false;
    }

    // The hashes are compared in constant time, so the comparison time doesn't reveal how many bytes match.
    return CryptographicOperations.FixedTimeEquals(Derive(password, salt, iterations, expectedHash.Length), expectedHash);
  }

  private static byte[] Derive(string password, byte[] salt, int iterations, int size)
  {
    return KeyDerivation.Pbkdf2(password, salt, KeyDerivationPrf.HMACSHA256, iterations, size);
  }
}
