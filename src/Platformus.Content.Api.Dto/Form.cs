// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Form (e.g. feedback form).
/// </summary>
[Magicalized("/api/v1/forms")]
[AuthorizedOnly($"{nameof(Form)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Form)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Form)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Form)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Form)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Form : IDto<Domain.Models.Form>
{
  /// <summary>
  /// Form ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code (e.g. "Feedback").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// URL the visitor is redirected to after the form is submitted (e.g. "/thank-you"), or <c>null</c> to stay on the
  /// page (it shows the message then).
  /// </summary>
  public string? RedirectUrl { get; set; }

  /// <summary>
  /// Localizations of the form (e.g. the titles of the submit button).
  /// </summary>
  public IEnumerable<LocalizedForm>? LocalizedForms { get; set; }

  /// <summary>
  /// Fields of the form.
  /// </summary>
  public IEnumerable<Field>? Fields { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Form() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Form(Domain.Models.Form formModel)
  {
    this.Id = formModel.Id;
    this.Name = formModel.Name;
    this.Code = formModel.Code;
    this.RedirectUrl = formModel.RedirectUrl;
    this.LocalizedForms = formModel.LocalizedForms?.Select(lf => new LocalizedForm(lf)).ToList();
    this.Fields = formModel.Fields?.Select(f => new Field(f)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The localizations are included, the other related object lists aren't, they are changed separately.
  /// </remarks>
  public Domain.Models.Form ToModel()
  {
    return new Domain.Models.Form {
      Id = this.Id,
      Name = this.Name,
      Code = this.Code,
      RedirectUrl = this.RedirectUrl,
      LocalizedForms = this.LocalizedForms?.Select(lf => lf.ToModel())
    };
  }

  /// <summary>
  /// Returns the localization for the current culture, adding an empty one if it is missing.
  /// </summary>
  public LocalizedForm Localized()
  {
    return this.Localized(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedForms"/> if it is missing.
  /// </summary>
  public LocalizedForm Localized(string cultureId)
  {
    LocalizedForm? localizedForm = this.LocalizedForms?.FirstOrDefault(lf => lf.Culture?.Id == cultureId);

    if (localizedForm != null)
      return localizedForm;

    localizedForm = new LocalizedForm { Culture = new Culture { Id = cultureId } };
    this.LocalizedForms = (this.LocalizedForms ?? Enumerable.Empty<LocalizedForm>()).Append(localizedForm).ToList();
    return localizedForm;
  }
}
