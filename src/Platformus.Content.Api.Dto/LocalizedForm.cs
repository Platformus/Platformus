// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Form localization for one culture. It's a part of the form, so it's changed with it (it has no API of its own).
/// </summary>
public class LocalizedForm : IDto<Domain.Models.LocalizedForm>
{
  /// <summary>
  /// Localized form.
  /// </summary>
  public Form? Form { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Title of the submit button in this culture (e.g. "Send"), or <c>null</c> for the default one of the site.
  /// </summary>
  public string? SubmitButtonTitle { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public LocalizedForm() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public LocalizedForm(Domain.Models.LocalizedForm localizedFormModel)
  {
    this.Form = localizedFormModel.Form == null ? null : new Form(localizedFormModel.Form);
    this.Culture = localizedFormModel.Culture == null ? null : new Culture(localizedFormModel.Culture);
    this.SubmitButtonTitle = localizedFormModel.SubmitButtonTitle;
  }

  /// <inheritdoc/>
  public Domain.Models.LocalizedForm ToModel()
  {
    return new Domain.Models.LocalizedForm {
      Form = this.Form?.ToModel(),
      Culture = this.Culture?.ToModel(),
      SubmitButtonTitle = this.SubmitButtonTitle
    };
  }
}
