// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Form localization for one culture.
/// </summary>
public class LocalizedForm : IModel<Data.Entities.LocalizedForm, LocalizedFormFilter>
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
  /// Creates an empty model.
  /// </summary>
  public LocalizedForm() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedForm(Data.Entities.LocalizedForm localizedFormEntity) : this(localizedFormEntity, mapForm: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedForm(Data.Entities.LocalizedForm localizedFormEntity, bool mapForm = true, bool mapCulture = true)
  {
    this.Form = mapForm ? localizedFormEntity.Form == null ? new Form { Id = localizedFormEntity.FormId } : new Form(localizedFormEntity.Form, mapFields: false, mapLocalizedForms: false) : null;
    this.Culture = mapCulture ? localizedFormEntity.Culture == null ? new Culture { Id = localizedFormEntity.CultureId } : new Culture(localizedFormEntity.Culture) : null;
    this.SubmitButtonTitle = localizedFormEntity.SubmitButtonTitle;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedForm ToEntity()
  {
    return new Data.Entities.LocalizedForm {
      FormId = this.Form?.Id ?? 0,
      CultureId = this.Culture!.Id,
      SubmitButtonTitle = string.IsNullOrWhiteSpace(this.SubmitButtonTitle) ? null : this.SubmitButtonTitle
    };
  }
}
