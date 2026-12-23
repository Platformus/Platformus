// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.UnitTests.Authentication;

/// <summary>
/// The password hashes.
/// </summary>
public class PasswordHasherTests
{
  private readonly PasswordHasher passwordHasher = new PasswordHasher();

  [Fact]
  public void Verify_SamePassword_ReturnsTrue()
  {
    string hash = this.passwordHasher.Hash("correct horse battery staple");

    Assert.True(this.passwordHasher.Verify("correct horse battery staple", hash));
  }

  [Fact]
  public void Verify_OtherPassword_ReturnsFalse()
  {
    string hash = this.passwordHasher.Hash("correct horse battery staple");

    Assert.False(this.passwordHasher.Verify("correct horse battery stapler", hash));
    Assert.False(this.passwordHasher.Verify(string.Empty, hash));
  }

  [Fact]
  public void Hash_SamePasswordTwice_ReturnsDifferentSaltedHashes()
  {
    string hash1 = this.passwordHasher.Hash("password");
    string hash2 = this.passwordHasher.Hash("password");
    string[] parts = hash1.Split(':');

    Assert.NotEqual(hash1, hash2);
    Assert.Equal(4, parts.Length);
    Assert.Equal("PBKDF2-SHA256", parts[0]);
    Assert.Equal("600000", parts[1]);
    Assert.Equal(16, Convert.FromBase64String(parts[2]).Length);
    Assert.Equal(32, Convert.FromBase64String(parts[3]).Length);
  }

  [Theory]
  [InlineData("")]
  [InlineData("PBKDF2-SHA256:600000:AAAA")]
  [InlineData("PBKDF2-SHA256:600000:AAAA:AAAA:AAAA")]
  [InlineData("PBKDF2-SHA1:600000:AAAAAAAAAAAAAAAAAAAAAA==:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
  [InlineData("PBKDF2-SHA256:0:AAAAAAAAAAAAAAAAAAAAAA==:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
  [InlineData("PBKDF2-SHA256:-1:AAAAAAAAAAAAAAAAAAAAAA==:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
  [InlineData("PBKDF2-SHA256:abc:AAAAAAAAAAAAAAAAAAAAAA==:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
  [InlineData("PBKDF2-SHA256:600000:not base64!:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
  [InlineData("plain-text-password")]
  public void Verify_MalformedHash_ReturnsFalseWithoutException(string hash)
  {
    Assert.False(this.passwordHasher.Verify("password", hash));
  }

  [Fact]
  public void Verify_HashWithOtherIterationCount_StillWorks()
  {
    // A hash created before the iteration count was changed: the count is stored in the hash.
    byte[] salt = RandomNumberGenerator.GetBytes(16);
    byte[] hash = KeyDerivation.Pbkdf2("password", salt, KeyDerivationPrf.HMACSHA256, 100000, 32);
    string storedHash = $"PBKDF2-SHA256:100000:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";

    Assert.True(this.passwordHasher.Verify("password", storedHash));
    Assert.False(this.passwordHasher.Verify("other", storedHash));
  }
}
