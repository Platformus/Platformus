// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Signing;

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// Issues and checks the tokens of the private files (see <c>File.IsPrivate</c>): such a file is delivered only by its
/// URL with the token (e.g. "/files/k3f9x2qa/cv.pdf?token=1767225600.Kx3v..."), so the delivery of the files doesn't
/// need to know the users. A token is the expiration time and the signature of it with the ID of the file (see
/// <see cref="Signer"/>), so it's valid only for the file it's issued for, for
/// <see cref="FileStorageOptions.TokenLifetime"/>. The expiration time is rounded up to five minutes, so the tokens of
/// a file issued in that time are the same and the browsers cache the file by its URL.
/// </summary>
public class FileTokenService
{
  private const string Purpose = "files";

  private static readonly TimeSpan ExpirationStep = TimeSpan.FromMinutes(5);

  private readonly Signer signer;
  private readonly TimeSpan lifetime;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FileTokenService(IOptions<FileStorageOptions> fileStorageOptions, Signer signer)
  {
    this.signer = signer;
    this.lifetime = fileStorageOptions.Value.TokenLifetime;
  }

  /// <summary>
  /// Issues the token of the file.
  /// </summary>
  /// <param name="fileId">ID of the file.</param>
  /// <returns>Token.</returns>
  /// <exception cref="InvalidOperationException">The server key isn't set.</exception>
  public string CreateToken(string fileId)
  {
    return this.signer.CreateToken(Purpose, fileId, this.lifetime, ExpirationStep);
  }

  /// <summary>
  /// Checks the token of the file: it's issued for this file and it isn't expired. There are no valid tokens without
  /// the server key, so the private files aren't delivered then.
  /// </summary>
  /// <param name="fileId">ID of the file.</param>
  /// <param name="token">Token from the URL.</param>
  /// <returns>Whether the token is valid.</returns>
  public bool IsValid(string fileId, string? token)
  {
    return this.signer.IsTokenValid(Purpose, fileId, token);
  }
}
