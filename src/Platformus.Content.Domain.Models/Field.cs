// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Form field (e.g. email in the feedback form).
/// </summary>
public class Field : IModel<Data.Entities.Field, FieldFilter>
{
  /// <summary>
  /// Field ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Form the field belongs to.
  /// </summary>
  public Form? Form { get; set; }

  /// <summary>
  /// Code, unique within the form (e.g. "Email").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Field type.
  /// </summary>
  public FieldType? FieldType { get; set; }

  /// <summary>
  /// Whether the field must be filled in.
  /// </summary>
  public bool IsRequired { get; set; }

  /// <summary>
  /// Extensions of the files a file upload field accepts, separated by commas (e.g. "pdf, docx"). The ones of the
  /// configuration are accepted if not set (see <c>FormOptions.FileExtensions</c>).
  /// </summary>
  public string? FileExtensions { get; set; }

  /// <summary>
  /// Sort order within the form. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Localizations (the field name in each culture).
  /// </summary>
  public IEnumerable<LocalizedField>? LocalizedFields { get; set; }

  /// <summary>
  /// Options to choose from (radio button and drop-down lists only).
  /// </summary>
  public IEnumerable<FieldOption>? FieldOptions { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Field() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Field(Data.Entities.Field fieldEntity) : this(fieldEntity, mapForm: true, mapFieldType: true, mapLocalizedFields: true, mapFieldOptions: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Field(Data.Entities.Field fieldEntity, bool mapForm = true, bool mapFieldType = true, bool mapLocalizedFields = true, bool mapFieldOptions = true)
  {
    this.Id = fieldEntity.Id;
    this.Form = mapForm ? fieldEntity.Form == null ? new Form { Id = fieldEntity.FormId } : new Form(fieldEntity.Form, mapFields: false) : null;
    this.Code = fieldEntity.Code;
    this.FieldType = mapFieldType ? fieldEntity.FieldType == null ? new FieldType { Id = fieldEntity.FieldTypeId } : new FieldType(fieldEntity.FieldType) : null;
    this.IsRequired = fieldEntity.IsRequired;
    this.FileExtensions = fieldEntity.FileExtensions;
    this.Position = fieldEntity.Position;
    this.LocalizedFields = mapLocalizedFields ? fieldEntity.LocalizedFields?.Select(lf => new LocalizedField(lf, mapField: false)).ToList() : null;
    this.FieldOptions = mapFieldOptions ? fieldEntity.FieldOptions?.Select(fo => new FieldOption(fo, mapField: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included, other related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.Field ToEntity()
  {
    return new Data.Entities.Field {
      Id = this.Id,
      FormId = this.Form?.Id ?? 0,
      Code = this.Code!,
      FieldTypeId = this.FieldType!.Id,
      IsRequired = this.IsRequired,
      FileExtensions = this.FileExtensions,
      Position = this.Position ?? 0,
      LocalizedFields = this.LocalizedFields?.Select(lf => lf.ToEntity()).ToList(),
    };
  }
}
