// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

/// <summary>
/// Handles the submissions of the forms that have it (e.g. sends them by email). A form refers to its handlers by the
/// full names of their C# classes, so an app adds its own handler by registering it as a service
/// (<c>services.AddScoped&lt;IFormHandler, SlackFormHandler&gt;()</c>), and the admin panel offers it for the forms.
/// The handlers of a form are run one by one in the request, so an error is returned to the one who submits the form.
/// </summary>
public interface IFormHandler
{
  /// <summary>
  /// Name of the handler: a key of the resources of the admin panel (e.g. "FormHandlers.Email") or the text itself.
  /// </summary>
  string Name { get; }

  /// <summary>
  /// Parameters of the handler, the admin panel shows their editors.
  /// </summary>
  IEnumerable<FormHandlerParameter> Parameters { get; }

  /// <summary>
  /// Checks the parameters of the handler of a form when it's saved.
  /// </summary>
  /// <param name="parameters">Parameters as a JSON object (see <see cref="JsonParameters"/>).</param>
  /// <returns>Error messages, empty if the parameters are valid.</returns>
  IEnumerable<string> GetParameterErrors(string? parameters);

  /// <summary>
  /// Handles a submission.
  /// </summary>
  /// <param name="submission">Checked values of the form.</param>
  /// <param name="parameters">Parameters of the handler of the form as a JSON object.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <exception cref="FluentValidation.ValidationException">A value can't be handled (e.g. it's invalid for an object).</exception>
  Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default);
}
