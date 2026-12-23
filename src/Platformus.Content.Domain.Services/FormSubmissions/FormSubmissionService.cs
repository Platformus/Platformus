// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Accepts the submissions of the forms: checks the values by the fields (and the extensions and the sizes of the files,
/// see <see cref="FormOptions"/>), runs the handlers of the form one by one, and publishes
/// <see cref="FormSubmittedEvent"/> (e.g. for the webhooks).
/// </summary>
public class FormSubmissionService
{
  private readonly IService<int, Form, FormFilter> formService;
  private readonly IService<int, FormHandler, FormHandlerFilter> formHandlerService;
  private readonly IEnumerable<IFormHandler> formHandlers;
  private readonly IEnumerable<IFieldValidator> fieldValidators;
  private readonly IEventPublisher eventPublisher;
  private readonly FormOptions options;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FormSubmissionService(IService<int, Form, FormFilter> formService, IService<int, FormHandler, FormHandlerFilter> formHandlerService, IEnumerable<IFormHandler> formHandlers, IEnumerable<IFieldValidator> fieldValidators, IEventPublisher eventPublisher, IOptions<FormOptions> options)
  {
    this.formService = formService;
    this.formHandlerService = formHandlerService;
    this.formHandlers = formHandlers;
    this.fieldValidators = fieldValidators;
    this.eventPublisher = eventPublisher;
    this.options = options.Value;
  }

  /// <summary>
  /// Submits a form.
  /// </summary>
  /// <param name="formCode">Code of the form.</param>
  /// <param name="values">Values by the field codes (ignoring case), the ones of the unknown fields are skipped.</param>
  /// <param name="files">Uploaded files by the field codes (ignoring case).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>false</c> if there is no such form or it has no handlers, so it doesn't accept the submissions.</returns>
  /// <exception cref="ValidationException">A value is invalid. The failures are named by the field codes.</exception>
  /// <exception cref="InvalidOperationException">
  /// A handler of the form or a validator of a field type isn't registered (e.g. its class is renamed).
  /// </exception>
  public async Task<bool> SubmitAsync(string formCode, IReadOnlyDictionary<string, string?> values, IReadOnlyDictionary<string, FormSubmissionFile> files, CancellationToken cancellationToken = default)
  {
    Form? form = (await this.formService.GetAllAsync(
      new FormFilter(code: new StringFilter(equals: formCode)),
      inclusions: [
        new InclusionBuilder<Form>().Add(f => f.Fields).ThenAdd(f => f.LocalizedFields).Build(),
        new InclusionBuilder<Form>().Add(f => f.Fields).ThenAdd(f => f.FieldType).Build(),
        new InclusionBuilder<Form>().Add(f => f.Fields).ThenAdd(f => f.FieldOptions).ThenAdd(fo => fo.LocalizedFieldOptions).Build()
      ],
      cancellationToken: cancellationToken
    ))?.FirstOrDefault();

    if (form == null)
      return false;

    List<FormHandler> formHandlers = (await this.formHandlerService.GetAllAsync(
      new FormHandlerFilter(form: new FormFilter(id: new IntegerFilter(equals: form.Id))),
      cancellationToken: cancellationToken
    ))?.OrderBy(fh => fh.Position).ToList() ?? [];

    if (formHandlers.Count == 0)
      return false;

    FormSubmission submission = await this.CheckAsync(form, values, files, cancellationToken);

    foreach (FormHandler formHandler in formHandlers)
    {
      IFormHandler handler = this.formHandlers.FirstOrDefault(h => h.GetType().FullName == formHandler.CSharpClassName)
        ?? throw new InvalidOperationException($"There is no '{formHandler.CSharpClassName}' form handler.");

      await handler.HandleAsync(submission, formHandler.Parameters, cancellationToken);
    }

    await this.eventPublisher.PublishAsync(new FormSubmittedEvent(submission));
    return true;
  }

  // Checks the values by the fields and returns them by the field codes, without the empty ones.
  private async Task<FormSubmission> CheckAsync(Form form, IReadOnlyDictionary<string, string?> values, IReadOnlyDictionary<string, FormSubmissionFile> files, CancellationToken cancellationToken)
  {
    Dictionary<string, string?> valuesByCodes = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
    Dictionary<string, FormSubmissionFile> filesByCodes = new Dictionary<string, FormSubmissionFile>(files, StringComparer.OrdinalIgnoreCase);
    Dictionary<string, string> checkedValues = [];
    Dictionary<string, FormSubmissionFile> checkedFiles = [];
    List<ValidationFailure> failures = [];

    foreach (Field field in (form.Fields ?? []).OrderBy(f => f.Position))
    {
      string code = field.Code!;
      string? fieldTypeId = field.FieldType?.Id;
      string? value = valuesByCodes.GetValueOrDefault(code)?.Trim();

      if (string.IsNullOrEmpty(value))
        value = null;

      string? validatorCSharpClassName = field.FieldType?.ValidatorCSharpClassName;

      if (validatorCSharpClassName != null)
      {
        IFieldValidator fieldValidator = this.fieldValidators.FirstOrDefault(fv => fv.GetType().FullName == validatorCSharpClassName)
          ?? throw new InvalidOperationException($"There is no '{validatorCSharpClassName}' field validator.");

        if (!await fieldValidator.IsValidAsync(value, cancellationToken))
          failures.Add(new ValidationFailure(code, "The value isn't valid."));
      }

      // A captcha has no value of its own.
      if (FieldTypes.IsCaptcha(fieldTypeId)) continue;

      if (fieldTypeId == FieldTypes.FileUpload)
      {
        if (filesByCodes.TryGetValue(code, out FormSubmissionFile? file))
        {
          IReadOnlyList<string> extensions = this.options.GetFileExtensions(field.FileExtensions);

          if (file.Length > this.options.MaxFileSize)
            failures.Add(new ValidationFailure(code, "The file is too large."));

          else if (!extensions.Contains(Path.GetExtension(file.Filename).TrimStart('.'), StringComparer.OrdinalIgnoreCase))
            failures.Add(new ValidationFailure(code, $"Allowed file types: {string.Join(", ", extensions)}."));

          else checkedFiles[code] = file;
        }

        else if (field.IsRequired)
          failures.Add(new ValidationFailure(code, "The file is required."));
      }

      else if (fieldTypeId == FieldTypes.Checkbox)
      {
        bool isChecked = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);

        if (field.IsRequired && !isChecked)
          failures.Add(new ValidationFailure(code, "The value is required."));

        checkedValues[code] = isChecked ? "true" : "false";
      }

      else if (value == null)
      {
        if (field.IsRequired)
          failures.Add(new ValidationFailure(code, "The value is required."));
      }

      // The value of an option is accepted in any culture, as the form could be shown in any of them.
      else if (FieldTypes.HasOptions(fieldTypeId) && !(field.FieldOptions ?? []).Any(fo => (fo.LocalizedFieldOptions ?? []).Any(lfo => lfo.Value == value)))
        failures.Add(new ValidationFailure(code, "The value isn't one of the options."));

      else checkedValues[code] = value;
    }

    if (failures.Count != 0)
      throw new ValidationException(failures);

    return new FormSubmission(form, checkedValues, checkedFiles);
  }
}
