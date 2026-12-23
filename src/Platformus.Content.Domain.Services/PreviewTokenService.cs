// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Platformus.Core.Domain.Services.Signing;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Issues and checks the tokens of the previews of the objects: the website shows an object that isn't published by
/// its URL with the token (e.g. "/about?preview=1767225600.Kx3v..."), so a draft can be viewed (or sent to someone)
/// before it's published. A token is the expiration time and the signature of it with the ID of the object (see
/// <see cref="Signer"/>), so it's valid only for the object it's issued for (even if its URL changes) for a day, and it
/// can't be revoked before (except by changing the server key, it revokes all of them).
/// </summary>
public class PreviewTokenService
{
  /// <summary>
  /// Name of the query string parameter with the token.
  /// </summary>
  public const string ParameterName = "preview";

  private const string Purpose = "preview";

  /// <summary>
  /// Time a token is valid for.
  /// </summary>
  public static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);

  private readonly Signer signer;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public PreviewTokenService(Signer signer)
  {
    this.signer = signer;
  }

  /// <summary>
  /// Issues the token of the preview of the object.
  /// </summary>
  /// <param name="objectId">ID of the object.</param>
  /// <returns>Token.</returns>
  /// <exception cref="InvalidOperationException">The server key isn't set.</exception>
  public string CreateToken(int objectId)
  {
    return this.signer.CreateToken(Purpose, objectId.ToString(CultureInfo.InvariantCulture), Lifetime);
  }

  /// <summary>
  /// Checks the token of the preview of the object: it's issued for this object and it isn't expired.
  /// </summary>
  /// <param name="objectId">ID of the object.</param>
  /// <param name="token">Token from the URL.</param>
  /// <returns>Whether the token is valid.</returns>
  public bool IsValid(int objectId, string? token)
  {
    return this.signer.IsTokenValid(Purpose, objectId.ToString(CultureInfo.InvariantCulture), token);
  }
}
