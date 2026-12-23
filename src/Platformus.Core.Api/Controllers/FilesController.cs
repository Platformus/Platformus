// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Api.Controllers;

/// <summary>
/// File API (the file manager of the admin panel). The files and folders are listed, renamed, and deleted the standard
/// way (with the DTO policies), and uploaded and created by the custom action (see <see cref="IFileService"/>). The
/// files are delivered by Platformus.Files. The validation errors (e.g. a taken name) are returned as the validation problems.
/// </summary>
[Route("api/v1/files")]
public class FilesController : MagicalizedController<string, Domain.Models.File, Dto.File, FileFilter>
{
  /// <summary>
  /// Policy of uploading files and creating folders. The other actions get the DTO policies.
  /// </summary>
  public const string PostPolicyName = "File.Post";

  private readonly IFileService fileService;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public FilesController(IFileService fileService)
    : base(fileService)
  {
    this.fileService = fileService;
  }

  /// <summary>
  /// Uploads a file (if there is the content) or creates a folder (if there isn't), see
  /// <see cref="IFileService.CreateAsync(Domain.Models.File, Stream?, CancellationToken)"/>.
  /// The values are sent as the form fields, so the content can be sent with them.
  /// </summary>
  /// <param name="file">
  /// The file or folder: the parent folder (its ID, the "Parent.Id" field), the name (the name of a file is taken from
  /// the content if it's empty), and whether a file is private (the "IsPrivate" field, a temporary file is always
  /// private).
  /// </param>
  /// <param name="content">Content of the file, or <c>null</c> for a folder.</param>
  /// <param name="isTemporary">
  /// Whether the file is uploaded into the hidden folder of the temporary files (see
  /// <see cref="IFileService.GetOrCreateTempFolderAsync"/>), as its final folder isn't known yet (e.g. by an object
  /// form, the file is moved when the object is saved).
  /// </param>
  /// <param name="folder">
  /// The path of the folder to upload the file into instead of the parent ID (e.g. "products"), it's created if it's
  /// missing (see <see cref="IFileService.GetOrCreateFolderAsync"/>). The forms of the custom entities use it to keep
  /// their files in their own folders.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 201 with the created file or folder, or 400 if the file is empty, the name of a folder is invalid or taken, or the
  /// parent doesn't exist.
  /// </returns>
  [HttpPost]
  [Consumes("multipart/form-data")]
  [Authorize(Policy = PostPolicyName)]
  public async Task<ActionResult<Dto.File>> CreateAsync([FromForm] Dto.File file, IFormFile? content, [FromForm] bool isTemporary = false, [FromForm] string? folder = null, CancellationToken cancellationToken = default)
  {
    // E.g. the file is larger than the limit (see FileStorageOptions.MaxFileSize), then the form can't be read.
    if (!this.ModelState.IsValid) return this.ValidationProblem(this.ModelState);

    Domain.Models.File model = file.ToModel();
    Domain.Models.File createdFile;

    if (content == null)
      createdFile = await this.fileService.CreateAsync(model, null, cancellationToken);

    else
    {
      if (content.Length == 0)
        return this.Invalid("The file is empty.");

      if (string.IsNullOrWhiteSpace(model.Name))
        model.Name = content.FileName;

      if (isTemporary)
        model.Parent = await this.fileService.GetOrCreateTempFolderAsync(cancellationToken);

      else if (!string.IsNullOrWhiteSpace(folder))
        model.Parent = await this.fileService.GetOrCreateFolderAsync(folder, cancellationToken);

      using (Stream stream = content.OpenReadStream())
        createdFile = await this.fileService.CreateAsync(model, stream, cancellationToken);
    }

    return this.StatusCode(StatusCodes.Status201Created, new Dto.File(createdFile));
  }

  // The validation error that isn't about a specific value of the request.
  private ActionResult Invalid(string message)
  {
    this.ModelState.AddModelError(string.Empty, message);
    return this.ValidationProblem(this.ModelState);
  }
}
