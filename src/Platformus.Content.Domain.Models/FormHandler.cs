// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Handler of the submissions of a form (e.g. sends them by email). The handlers of a form are run one by one.
/// </summary>
public class FormHandler : IModel<Data.Entities.FormHandler, FormHandlerFilter>
{
  /// <summary>
  /// Handler ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Form the handler belongs to.
  /// </summary>
  public Form? Form { get; set; }

  /// <summary>
  /// Full name of the C# class of the handler (e.g. "Platformus.Content.Domain.Services.FormSubmissions.EmailFormHandler").
  /// </summary>
  public string? CSharpClassName { get; set; }

  /// <summary>
  /// Parameters of the handler as a JSON object (e.g. {"recipients":"info@example.com"}, see <see cref="JsonParameters"/>).
  /// </summary>
  public string? Parameters { get; set; }

  /// <summary>
  /// Order the handlers of the form are run in. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public FormHandler() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public FormHandler(Data.Entities.FormHandler formHandlerEntity) : this(formHandlerEntity, mapForm: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public FormHandler(Data.Entities.FormHandler formHandlerEntity, bool mapForm = true)
  {
    this.Id = formHandlerEntity.Id;
    this.Form = mapForm ? formHandlerEntity.Form == null ? new Form { Id = formHandlerEntity.FormId } : new Form(formHandlerEntity.Form, mapFields: false) : null;
    this.CSharpClassName = formHandlerEntity.CSharpClassName;
    this.Parameters = formHandlerEntity.Parameters;
    this.Position = formHandlerEntity.Position;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.FormHandler ToEntity()
  {
    return new Data.Entities.FormHandler {
      Id = this.Id,
      FormId = this.Form?.Id ?? 0,
      CSharpClassName = this.CSharpClassName!,
      Parameters = this.Parameters,
      Position = this.Position ?? 0
    };
  }
}
