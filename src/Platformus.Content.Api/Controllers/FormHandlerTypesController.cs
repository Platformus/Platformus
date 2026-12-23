// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platformus.Content.Api.Dto;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Controllers;

/// <summary>
/// Form handlers available on the server (the registered <see cref="IFormHandler"/> services), so the admin panel
/// offers the ones added by the app too.
/// </summary>
[Route("api/v1/form-handler-types")]
[ApiExplorerSettings]
public class FormHandlerTypesController : ControllerBase
{
  private readonly IEnumerable<IFormHandler> formHandlers;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public FormHandlerTypesController(IEnumerable<IFormHandler> formHandlers)
  {
    this.formHandlers = formHandlers;
  }

  /// <summary>
  /// Gets the form handlers with their parameters.
  /// </summary>
  /// <returns>200 with the handlers in the order of their registration.</returns>
  [HttpGet]
  [Authorize(Policy = $"{nameof(FormHandler)}.{nameof(HttpMethod.Get)}")]
  public IActionResult Get()
  {
    return this.Ok(
      this.formHandlers.Select(fh => new FormHandlerType { CSharpClassName = fh.GetType().FullName, Name = fh.Name, Parameters = fh.Parameters })
    );
  }
}
