// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Api.Caching;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Core.Api.Files;

/// <summary>
/// Issues the tokens of the private files (see <see cref="FileTokenService"/>) in the responses of the API, only to the
/// users who can view the files (with the permissions of the files, it's checked before each action). The files of the
/// DTOs get the tokens as they are written, the other types of the files can get them the same way (e.g. the files of
/// the objects). A response with a token isn't cached (see <see cref="ContentCache"/>), as the tokens expire.
/// </summary>
public class FileTokenIssuer
{
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly FileTokenService fileTokenService;

  /// <summary>
  /// Whether the user of the request can get the tokens. It's set before the action.
  /// </summary>
  public bool CanIssue { get; internal set; }

  /// <summary>
  /// Creates the issuer.
  /// </summary>
  public FileTokenIssuer(IHttpContextAccessor httpContextAccessor, FileTokenService fileTokenService)
  {
    this.httpContextAccessor = httpContextAccessor;
    this.fileTokenService = fileTokenService;
  }

  /// <summary>
  /// Returns the token of the file if it's private and the user can get it.
  /// </summary>
  /// <param name="fileId">ID of the file.</param>
  /// <param name="isPrivate">Whether the file is private.</param>
  /// <returns>Token, or <c>null</c> if the file is public or the user can't get it.</returns>
  public string? GetToken(string fileId, bool isPrivate)
  {
    if (!this.CanIssue || !isPrivate)
      return null;

    HttpContext? httpContext = this.httpContextAccessor.HttpContext;

    if (httpContext != null)
      ContentCache.ExcludeResponse(httpContext);

    return this.fileTokenService.CreateToken(fileId);
  }

  /// <summary>
  /// Returns the issuer of the current request (e.g. for a JSON converter, as it's shared by the requests).
  /// </summary>
  /// <param name="httpContextAccessor">Accessor of the HTTP context.</param>
  /// <returns>Issuer, or <c>null</c> outside of a request (e.g. in a background task).</returns>
  public static FileTokenIssuer? GetCurrent(IHttpContextAccessor httpContextAccessor)
  {
    return httpContextAccessor.HttpContext?.RequestServices.GetService<FileTokenIssuer>();
  }
}
