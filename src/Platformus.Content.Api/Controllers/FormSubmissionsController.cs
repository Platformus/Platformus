// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Domain.Services.FormSubmissions;

namespace Platformus.Content.Api.Controllers;

/// <summary>
/// Submissions of the forms by anyone (e.g. the visitors of a site or the users of an app), so it's anonymous. The form
/// is the code in the "_form" value, the other values (and the files) are named by the field codes, e.g.
/// "_form=Feedback&amp;Name=Neil&amp;Message=One+small+step". The names starting with "_" are reserved, as the codes
/// can't start with it.
/// The form must have the handlers (see <see cref="IFormHandler"/>), they are run one by one.
/// A bot is told apart by the hidden "_honeypot" field: the frontend renders it invisible, so only a bot fills it in,
/// then the submission is accepted but not handled.
/// </summary>
[Route("api/v1/form-submissions")]
[ApiExplorerSettings]
public class FormSubmissionsController : ControllerBase
{
  /// <summary>
  /// Name of the value with the code of the form.
  /// </summary>
  public const string FormKey = "_form";

  /// <summary>
  /// Name of the hidden field that only a bot fills in.
  /// </summary>
  public const string HoneypotKey = "_honeypot";

  private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new FileExtensionContentTypeProvider();

  private readonly FormSubmissionService formSubmissionService;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public FormSubmissionsController(FormSubmissionService formSubmissionService)
  {
    this.formSubmissionService = formSubmissionService;
  }

  /// <summary>
  /// Submits a form.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 204 if the form is submitted, 400 if a value or a file is invalid (the errors are named by the field codes), or 404
  /// if there is no such form or it has no handlers.
  /// </returns>
  [HttpPost]
  [AllowAnonymous]
  [Consumes("multipart/form-data", "application/x-www-form-urlencoded")]
  public async Task<IActionResult> PostAsync(CancellationToken cancellationToken = default)
  {
    IFormCollection form = await this.Request.ReadFormAsync(cancellationToken);
    string? formCode = form[FormKey];

    if (string.IsNullOrWhiteSpace(formCode))
      return this.NotFound();

    if (!string.IsNullOrEmpty(form[HoneypotKey]))
      return this.NoContent();

    Dictionary<string, string?> values = form.Where(v => !v.Key.StartsWith('_')).ToDictionary(v => v.Key, v => (string?)v.Value.ToString());
    Dictionary<string, FormSubmissionFile> files = [];

    // The extensions and the sizes of the files are checked by the fields (see FormOptions).
    foreach (IFormFile file in form.Files.Where(f => f.Length != 0))
    {
      // The type is detected by the extension (the one sent by the browser can't be trusted). The content is read by
      // the handlers from the request (ASP.NET keeps the large files on the disk).
      files[file.Name] = new FormSubmissionFile(
        file.FileName,
        ContentTypeProvider.TryGetContentType(file.FileName, out string? contentType) ? contentType : "application/octet-stream",
        file.Length,
        file.OpenReadStream
      );
    }

    try
    {
      if (!await this.formSubmissionService.SubmitAsync(formCode, values, files, cancellationToken))
        return this.NotFound();
    }

    catch (ValidationException e)
    {
      return this.ValidationProblem(new ValidationProblemDetails(
        e.Errors.GroupBy(f => f.PropertyName).ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray())
      ));
    }

    return this.NoContent();
  }
}
