// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;

namespace Platformus.Website.Forms;

/// <summary>
/// Renders a form by its code (e.g. <c>&lt;vc:form code="Feedback" /&gt;</c>) with the BEM classes ("form",
/// "form__field", "field__label" etc.), the title of the submit button is the one of the form in the current culture.
/// It's submitted to <see cref="WebsiteOptions.FormSubmissionsPath"/> without JavaScript. After a successful submission
/// the visitor is redirected to the URL of the form if it's set (e.g. "/thank-you"), otherwise returns to the page. If
/// there are errors, the visitor returns to the page, and the form shows the entered values with the errors next to the
/// fields. The bots are caught by the hidden honeypot field.
/// The views can be replaced by the app's ones: "Views/Shared/Components/Form/Default.cshtml" (the form,
/// <see cref="FormViewModel"/>), "Views/Shared/_Field.cshtml" (a field with its label and error,
/// <see cref="FieldViewModel"/>), and the views of the field types named by their IDs (e.g.
/// "Views/Shared/_TextBox.cshtml", or "Views/Shared/_ColorPicker.cshtml" for the "colorPicker" type added by the app).
/// Nothing is rendered if there is no such form.
/// </summary>
public class FormViewComponent : ViewComponent
{
  private readonly IService<int, Form, FormFilter> formService;
  private readonly WebsiteOptions options;
  private readonly FormOptions formOptions;

  /// <summary>
  /// Creates the view component.
  /// </summary>
  public FormViewComponent(IService<int, Form, FormFilter> formService, IOptions<WebsiteOptions> options, IOptions<FormOptions> formOptions)
  {
    this.formService = formService;
    this.options = options.Value;
    this.formOptions = formOptions.Value;
  }

  /// <summary>
  /// Renders the form.
  /// </summary>
  /// <param name="code">Form code.</param>
  /// <param name="additionalCssClass">CSS class added to the "form" one (e.g. "contacts__form").</param>
  /// <param name="submitButtonTitle">
  /// Title of the submit button instead of the one of the form (if the form has no title in the current culture, it's
  /// "Submit").
  /// </param>
  /// <returns>The form, or nothing if there is no such form.</returns>
  public async Task<IViewComponentResult> InvokeAsync(string code, string? additionalCssClass = null, string? submitButtonTitle = null)
  {
    Form? form = (await this.formService.GetAllAsync(
      new FormFilter { Code = new StringFilter { Equals = code } },
      inclusions: [
        new InclusionBuilder<Form>().Add(f => f.LocalizedForms).Build(),
        new InclusionBuilder<Form>().Add(f => f.Fields).ThenAdd(f => f.LocalizedFields).Build(),
        new InclusionBuilder<Form>().Add(f => f.Fields).ThenAdd(f => f.FieldOptions).ThenAdd(fo => fo.LocalizedFieldOptions).Build()
      ],
      cancellationToken: this.HttpContext.RequestAborted
    )).FirstOrDefault();

    if (form == null)
      return this.Content(string.Empty);

    string cultureId = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    FormSubmissionResult? result = FormSubmissionResult.Load(this.HttpContext, this.TempData, code);
    HttpRequest request = this.HttpContext.Request;

    return this.View(new FormViewModel {
      Code = form.Code!,
      AdditionalCssClass = additionalCssClass,
      SubmitButtonTitle = submitButtonTitle ?? NullIfEmpty(Localize(form.LocalizedForms, lf => lf.Culture?.Id, lf => lf.SubmitButtonTitle ?? string.Empty, cultureId)) ?? "Submit",
      Action = this.options.FormSubmissionsPath,
      Origin = $"{request.PathBase}{request.Path}{request.QueryString}",
      Fields = (form.Fields ?? []).OrderBy(f => f.Position).Select(f => new FieldViewModel {
        Name = Localize(f.LocalizedFields, lf => lf.Culture?.Id, lf => lf.Name ?? string.Empty, cultureId),
        Code = f.Code!,
        FieldTypeId = f.FieldType!.Id,
        IsRequired = f.IsRequired,
        FileExtensions = f.FieldType!.Id == FieldTypes.FileUpload ? this.formOptions.GetFileExtensions(f.FileExtensions) : [],
        Options = (f.FieldOptions ?? []).OrderBy(fo => fo.Position).Select(fo => Localize(fo.LocalizedFieldOptions, lfo => lfo.Culture?.Id, lfo => lfo.Value ?? string.Empty, cultureId)).ToList(),
        Value = result?.Values.GetValueOrDefault(f.Code!),
        Error = result?.Errors.GetValueOrDefault(f.Code!)
      }).ToList()
    });
  }

  private static string? NullIfEmpty(string text)
  {
    return string.IsNullOrEmpty(text) ? null : text;
  }

  // Returns the text in the culture, or in any other one if it's missing.
  private static string Localize<T>(IEnumerable<T>? localizations, Func<T, string?> getCultureId, Func<T, string> getText, string cultureId)
  {
    T? localization = localizations == null ? default : localizations.FirstOrDefault(l => getCultureId(l) == cultureId) ?? localizations.FirstOrDefault();

    return localization == null ? string.Empty : getText(localization);
  }
}
