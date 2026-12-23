// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Access token (JWT) parameters, the "AccessTokenGenerator" configuration section.
/// </summary>
public class AccessTokenGeneratorOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "AccessTokenGenerator";

  /// <summary>
  /// Minimum length of the server key in bytes (HMAC-SHA256 needs 32).
  /// </summary>
  public const int ServerKeyMinimumLength = 32;

  /// <summary>
  /// Secret key that signs and validates the access tokens, at least 32 characters.
  /// Keep it out of the source code (e.g. in user secrets or environment variables), as anyone who knows it can create
  /// valid tokens.
  /// </summary>
  public string? ServerKey { get; set; }

  /// <summary>
  /// Token issuer (the "iss" claim), validated when a token is received.
  /// </summary>
  public string? Issuer { get; set; }

  /// <summary>
  /// Token audience (the "aud" claim), validated when a token is received.
  /// </summary>
  public string? Audience { get; set; }

  /// <summary>
  /// Token lifetime in minutes, 15 by default. A refresh token is used to get a new one.
  /// </summary>
  public int Expires { get; set; } = 15;

  /// <summary>
  /// Allowed clock difference in seconds between the servers that issue and validate tokens, so a token is still
  /// accepted for this time after it expires. 30 by default: the tokens are usually issued and validated by the same
  /// server, and the time a token works after it expires (e.g. with the revoked permissions) is short.
  /// </summary>
  public int ClockSkew { get; set; } = 30;

  /// <summary>
  /// Checks whether the server key can be used: it's long enough (the placeholder of the sample configuration isn't).
  /// </summary>
  /// <returns><c>true</c> if the key can be used.</returns>
  public bool IsServerKeyValid()
  {
    return this.ServerKey != null && Encoding.UTF8.GetByteCount(this.ServerKey) >= ServerKeyMinimumLength;
  }
}
