// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using System.Text;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Generates the API keys and finds the users by them.
/// The secret is random (256 bits), so a fast hash (SHA-256) is enough: unlike a password, it can't be guessed by a
/// dictionary, and the hash is computed on each request.
/// </summary>
public class ApiKeyService : IApiKeyService
{
  /// <summary>
  /// Prefix of the API keys. It tells them from the access tokens and makes them easy to find (e.g. by secret scanners).
  /// </summary>
  public const string Prefix = "pfk_";

  // The lengths are in hexadecimal digits: 64 bits of the identifier and 256 bits of the secret.
  private const int IdentifierLength = 16;
  private const int SecretLength = 64;

  private readonly IService<int, Credential, CredentialFilter> credentialService;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ApiKeyService(IService<int, Credential, CredentialFilter> credentialService)
  {
    this.credentialService = credentialService;
  }

  /// <inheritdoc/>
  public bool IsApiKey(string? value)
  {
    return value?.StartsWith(Prefix, StringComparison.Ordinal) == true;
  }

  /// <inheritdoc/>
  public GeneratedApiKey Generate()
  {
    string identifier = RandomNumberGenerator.GetHexString(IdentifierLength, lowercase: true);
    string secret = RandomNumberGenerator.GetHexString(SecretLength, lowercase: true);

    return new GeneratedApiKey(identifier, Hash(secret), $"{Prefix}{identifier}_{secret}");
  }

  /// <inheritdoc/>
  public async Task<User?> GetUserAsync(string key, CancellationToken cancellationToken = default)
  {
    if (!TryParse(key, out string identifier, out string secret))
      return null;

    IEnumerable<Credential>? credentials = await this.credentialService.GetAllAsync(
      new CredentialFilter(
        credentialType: new CredentialTypeFilter(id: new StringFilter(equals: CredentialTypes.ApiKey)),
        identifier: new StringFilter(equals: identifier)
      ),
      inclusions: [UserClaims.CredentialInclusion],
      cancellationToken: cancellationToken
    );

    Credential? credential = credentials?.FirstOrDefault();

    if (credential?.Secret == null)
      return null;

    // The hashes are compared in constant time, so the response time doesn't tell how much of the secret matches.
    bool isMatching = CryptographicOperations.FixedTimeEquals(
      Encoding.ASCII.GetBytes(Hash(secret)),
      Encoding.ASCII.GetBytes(credential.Secret)
    );

    return isMatching ? credential.User : null;
  }

  private static bool TryParse(string key, out string identifier, out string secret)
  {
    identifier = string.Empty;
    secret = string.Empty;

    if (!key.StartsWith(Prefix, StringComparison.Ordinal))
      return false;

    string[] parts = key[Prefix.Length..].Split('_');

    if (parts.Length != 2 || parts[0].Length != IdentifierLength || parts[1].Length != SecretLength)
      return false;

    identifier = parts[0];
    secret = parts[1];
    return true;
  }

  private static string Hash(string secret)
  {
    return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
  }
}
