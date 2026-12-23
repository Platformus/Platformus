// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto.Validators;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

namespace Platformus.Content.Api.Services;

/// <inheritdoc cref="IFormHandlerChecker"/>
/// <remarks>
/// The handlers are the registered <see cref="IFormHandler"/> services.
/// </remarks>
public class FormHandlerChecker : IFormHandlerChecker
{
  private readonly IEnumerable<IFormHandler> formHandlers;

  /// <summary>
  /// Creates the checker.
  /// </summary>
  public FormHandlerChecker(IEnumerable<IFormHandler> formHandlers)
  {
    this.formHandlers = formHandlers;
  }

  /// <inheritdoc/>
  public bool Exists(string cSharpClassName)
  {
    return this.Find(cSharpClassName) != null;
  }

  /// <inheritdoc/>
  public IEnumerable<string> GetParameterErrors(string cSharpClassName, string? parameters)
  {
    return this.Find(cSharpClassName)?.GetParameterErrors(parameters) ?? [];
  }

  private IFormHandler? Find(string cSharpClassName)
  {
    return this.formHandlers.FirstOrDefault(fh => fh.GetType().FullName == cSharpClassName);
  }
}
