// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Authentication schemes Platformus registers.
/// </summary>
public class AuthenticationSchemes
{
  /// <summary>
  /// Scheme that authenticates the Platformus users by the bearer token: an access token (JWT) Platformus issues or an
  /// API key. It only chooses one of the two schemes below by the token prefix, so the policies specify just this one.
  /// It isn't the default scheme, so the app can have its own, and the Platformus policies specify it explicitly.
  /// </summary>
  public const string Platformus = "Platformus";

  /// <summary>
  /// Scheme that authenticates the Platformus users by the access tokens (JWT). It's used through
  /// <see cref="Platformus"/>.
  /// </summary>
  public const string PlatformusAccessToken = "Platformus.AccessToken";

  /// <summary>
  /// Scheme that authenticates the Platformus users by the API keys. It's used through <see cref="Platformus"/>.
  /// </summary>
  public const string PlatformusApiKey = "Platformus.ApiKey";
}
