// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Form (e.g. feedback form).
/// </summary>
public class Form : IModel<Data.Entities.Form, FormFilter>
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
  /// Localizations of the form.
  /// </summary>
  public IEnumerable<LocalizedForm>? LocalizedForms { get; set; }

  /// <summary>
  /// Fields of the form.
  /// </summary>
  public IEnumerable<Field>? Fields { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Form() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Form(Data.Entities.Form form) : this(form, mapFields: true, mapLocalizedForms: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Form(Data.Entities.Form form, bool mapFields = true, bool mapLocalizedForms = true)
  {
    this.Id = form.Id;
    this.Name = form.Name;
    this.Code = form.Code;
    this.RedirectUrl = form.RedirectUrl;
    this.LocalizedForms = mapLocalizedForms ? form.LocalizedForms?.Select(lf => new LocalizedForm(lf, mapForm: false)).ToList() : null;
    this.Fields = mapFields ? form.Fields?.Select(f => new Field(f, mapForm: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The localizations are included, the other related objects aren't.
  /// </remarks>
  public Data.Entities.Form ToEntity()
  {
    return new Data.Entities.Form {
      Id = this.Id,
      Name = this.Name!,
      Code = this.Code!,
      RedirectUrl = string.IsNullOrWhiteSpace(this.RedirectUrl) ? null : this.RedirectUrl,
      LocalizedForms = this.LocalizedForms?.Select(lf => lf.ToEntity()).ToList()
    };
  }
}
