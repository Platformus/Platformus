// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Generates the API keys and finds the users by them.
/// A key is "pfk_{identifier}_{secret}": the identifier is stored as it is (the credential identifier), so the
/// credential is found by it, and the secret is stored as a hash.
/// </summary>
public interface IApiKeyService
{
  /// <summary>
  /// Checks whether the value looks like an API key (has its prefix), so it isn't validated as an access token.
  /// </summary>
  /// <param name="value">Value to check (e.g. a bearer token).</param>
  /// <returns><c>true</c> if the value has the API key prefix.</returns>
  bool IsApiKey(string? value);

  /// <summary>
  /// Generates a new random API key.
  /// </summary>
  /// <returns>Key to show once, with the identifier and secret hash to store.</returns>
  GeneratedApiKey Generate();

  /// <summary>
  /// Finds the user the API key belongs to, with the user's roles and their permissions.
  /// </summary>
  /// <param name="key">API key.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>User, or null if the key is malformed, doesn't exist, or its secret doesn't match.</returns>
  Task<User?> GetUserAsync(string key, CancellationToken cancellationToken = default);
}
