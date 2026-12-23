// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.Core.Domain.Services.Signing;

/// <summary>
/// Signs the data with the server key (see <see cref="AccessTokenGeneratorOptions.ServerKey"/>), so the server can
/// trust what it gave out without storing it (e.g. the tokens of the private files, the URLs of the processed images,
/// the account tokens, the access tokens). A signature is HMAC-SHA256 with a key derived (HKDF) from the server key
/// and the purpose (e.g. "files"), so a signature of one purpose can't be used as one of another, and the server key
/// itself never signs anything. The purposes and the signed data of the existing signatures must not change, or the
/// ones given out before become invalid.
/// </summary>
public class Signer
{
  private readonly string? serverKey;
  private readonly TimeProvider timeProvider;
  private readonly ConcurrentDictionary<string, byte[]> keys = new ConcurrentDictionary<string, byte[]>();

  /// <summary>
  /// Whether the data can be signed: the server key is set (e.g. it isn't in the configuration of a separate file
  /// delivery).
  /// </summary>
  public bool CanSign => !string.IsNullOrEmpty(this.serverKey);

  /// <summary>
  /// Creates the signer.
  /// </summary>
  public Signer(IOptions<AccessTokenGeneratorOptions> accessTokenGeneratorOptions, TimeProvider timeProvider)
  {
    this.serverKey = accessTokenGeneratorOptions.Value.ServerKey;
    this.timeProvider = timeProvider;
  }

  /// <summary>
  /// Derives the key of the purpose from the server key (e.g. to sign the access tokens with it).
  /// </summary>
  /// <param name="purpose">Purpose of the key (e.g. "AccessTokens").</param>
  /// <returns>Key (32 bytes).</returns>
  /// <exception cref="InvalidOperationException">The server key isn't set.</exception>
  public byte[] DeriveKey(string purpose)
  {
    return this.GetKey(purpose).ToArray();
  }

  /// <summary>
  /// Returns the signature of the data.
  /// </summary>
  /// <param name="purpose">Purpose of the signature (e.g. "images").</param>
  /// <param name="data">Data to sign.</param>
  /// <param name="length">Length of the signature in bytes (e.g. 16 for a shorter URL), or <c>null</c> for 32.</param>
  /// <returns>Signature (Base64Url).</returns>
  /// <exception cref="InvalidOperationException">The server key isn't set.</exception>
  public string Sign(string purpose, string data, int? length = null)
  {
    return Base64Url.EncodeToString(this.ComputeSignature(purpose, data, length));
  }

  /// <summary>
  /// Checks the signature of the data. There are no valid signatures without the server key.
  /// </summary>
  /// <param name="purpose">Purpose of the signature (e.g. "images").</param>
  /// <param name="data">Data that is signed.</param>
  /// <param name="signature">Signature to check.</param>
  /// <param name="length">Length of the signature in bytes, the same as it's signed with.</param>
  /// <returns><c>true</c> if the signature is valid.</returns>
  public bool Verify(string purpose, string data, string? signature, int? length = null)
  {
    if (!this.CanSign || string.IsNullOrEmpty(signature))
      return false;

    byte[] bytes;

    try
    {
      bytes = Base64Url.DecodeFromChars(signature);
    }

    catch (FormatException)
    {
      return false;
    }

    // The signatures are compared in constant time, so the comparison time doesn't reveal how many bytes match.
    return CryptographicOperations.FixedTimeEquals(this.ComputeSignature(purpose, data, length), bytes);
  }

  /// <summary>
  /// Creates a token that is valid for the data for the time (e.g. "1767225600.Kx3v..."): the expiration time (Unix
  /// seconds) and the signature of it with the data.
  /// </summary>
  /// <param name="purpose">Purpose of the token (e.g. "files").</param>
  /// <param name="data">Data the token is valid for (e.g. the ID of a file).</param>
  /// <param name="lifetime">Time the token is valid for.</param>
  /// <param name="step">
  /// Step the expiration time is rounded up to (e.g. five minutes, so the tokens created in that time are the same and
  /// the URLs with them are cached), or <c>null</c>.
  /// </param>
  /// <returns>Token.</returns>
  /// <exception cref="InvalidOperationException">The server key isn't set.</exception>
  public string CreateToken(string purpose, string data, TimeSpan lifetime, TimeSpan? step = null)
  {
    long expires = this.timeProvider.GetUtcNow().Add(lifetime).ToUnixTimeSeconds();

    if (step != null)
    {
      long seconds = (long)step.Value.TotalSeconds;

      expires = (expires + seconds - 1) / seconds * seconds;
    }

    string expiresText = expires.ToString(CultureInfo.InvariantCulture);

    return $"{expiresText}.{this.Sign(purpose, $"{expiresText}:{data}")}";
  }

  /// <summary>
  /// Checks the token: it's created for the data (see <see cref="CreateToken"/>) and isn't expired.
  /// </summary>
  /// <param name="purpose">Purpose of the token (e.g. "files").</param>
  /// <param name="data">Data the token must be valid for (e.g. the ID of a file).</param>
  /// <param name="token">Token to check.</param>
  /// <returns><c>true</c> if the token is valid.</returns>
  public bool IsTokenValid(string purpose, string data, string? token)
  {
    if (string.IsNullOrEmpty(token))
      return false;

    string[] parts = token.Split('.');

    if (parts.Length != 2 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out long expires))
      return false;

    if (expires < this.timeProvider.GetUtcNow().ToUnixTimeSeconds())
      return false;

    return this.Verify(purpose, $"{parts[0]}:{data}", parts[1]);
  }

  private byte[] ComputeSignature(string purpose, string data, int? length)
  {
    byte[] signature = HMACSHA256.HashData(this.GetKey(purpose), Encoding.UTF8.GetBytes(data));

    return length == null ? signature : signature[..length.Value];
  }

  private byte[] GetKey(string purpose)
  {
    if (!this.CanSign)
      throw new InvalidOperationException($"The data can't be signed without {AccessTokenGeneratorOptions.SectionName}:ServerKey.");

    return this.keys.GetOrAdd(purpose, p => HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(this.serverKey!), 32, info: Encoding.UTF8.GetBytes(p)));
  }
}
