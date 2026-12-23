// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Form field (e.g. email in the feedback form).
/// </summary>
public class Field : IEntity<int>
{
  /// <summary>
  /// Field ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the form.
  /// </summary>
  public int FormId { get; set; }

  /// <summary>
  /// Code, unique within the form (e.g. "Email").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// ID of the field type (e.g. "textBox").
  /// </summary>
  public string FieldTypeId { get; set; } = null!;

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
  /// Sort order within the form.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Form the field belongs to.
  /// </summary>
  public virtual Form? Form { get; set; }

  /// <summary>
  /// Field type.
  /// </summary>
  public virtual FieldType? FieldType { get; set; }

  /// <summary>
  /// Localizations (the field name in each culture).
  /// </summary>
  public virtual ICollection<LocalizedField>? LocalizedFields { get; set; }

  /// <summary>
  /// Options to choose from (radio button and drop-down lists only).
  /// </summary>
  public virtual ICollection<FieldOption>? FieldOptions { get; set; }
}
