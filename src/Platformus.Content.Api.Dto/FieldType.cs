// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Form field type (e.g. text box).
/// </summary>
[Magicalized("/api/v1/field-types", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(FieldType)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
public class FieldType : IDto<Domain.Models.FieldType>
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
  /// Creates an empty DTO.
  /// </summary>
  public FieldType() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public FieldType(Domain.Models.FieldType fieldTypeModel)
  {
    this.Id = fieldTypeModel.Id;
    this.Name = fieldTypeModel.Name;
    this.ValidatorCSharpClassName = fieldTypeModel.ValidatorCSharpClassName;
    this.Position = fieldTypeModel.Position;
  }

  /// <inheritdoc/>
  public Domain.Models.FieldType ToModel()
  {
    return new Domain.Models.FieldType {
      Id = this.Id,
      Name = this.Name,
      ValidatorCSharpClassName = this.ValidatorCSharpClassName,
      Position = this.Position
    };
  }
}
