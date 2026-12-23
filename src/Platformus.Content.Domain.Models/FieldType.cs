// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Form field type (e.g. text box).
/// </summary>
public class FieldType : IModel<Data.Entities.FieldType, FieldTypeFilter>
{
  /// <summary>
  /// Field type ID (e.g. "textBox").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Localization key of the name (e.g. "FieldTypes.TextBox").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Full name of the C# class of the validator of the values (see <c>IFieldValidator</c>), or <c>null</c> if there are
  /// only the standard checks.
  /// </summary>
  public string? ValidatorCSharpClassName { get; set; }

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public FieldType() { }

  /// <summary>
  /// Creates a model from the entity.
  /// </summary>
  public FieldType(Data.Entities.FieldType fieldTypeEntity)
  {
    this.Id = fieldTypeEntity.Id;
    this.Name = fieldTypeEntity.Name;
    this.ValidatorCSharpClassName = fieldTypeEntity.ValidatorCSharpClassName;
    this.Position = fieldTypeEntity.Position;
  }

  /// <inheritdoc/>
  public Data.Entities.FieldType ToEntity()
  {
    return new Data.Entities.FieldType {
      Id = this.Id,
      Name = this.Name!,
      ValidatorCSharpClassName = this.ValidatorCSharpClassName,
      Position = this.Position
    };
  }
}
