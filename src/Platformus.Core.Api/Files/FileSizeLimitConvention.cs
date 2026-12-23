// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Platformus.Core.Api.Controllers;

namespace Platformus.Core.Api.Files;

// Applies the size limit of the uploaded files (see FileStorageOptions.MaxFileSize) to the upload action by the
// standard filters of [RequestSizeLimit] and [RequestFormLimits], as an attribute can't take a configured value.
internal sealed class FileSizeLimitConvention : IActionModelConvention
{
  // The request has the other form fields and the multipart boundaries besides the file.
  private const long FormOverhead = 1024 * 1024;

  private readonly long maxFileSize;

  public FileSizeLimitConvention(long maxFileSize)
  {
    this.maxFileSize = maxFileSize;
  }

  public void Apply(ActionModel action)
  {
    if (action.Controller.ControllerType != typeof(FilesController) || action.ActionMethod.Name != nameof(FilesController.CreateAsync)) return;

    action.Filters.Add(new RequestSizeLimitAttribute(this.maxFileSize + FormOverhead));
    action.Filters.Add(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = this.maxFileSize });
  }
}
