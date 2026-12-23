// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Field localization for one culture. It's a part of the field, so it's changed with it (it has no API of its own).
/// </summary>
public class LocalizedField : IDto<Domain.Models.LocalizedField>
{
  /// <summary>
  /// Localized field.
  /// </summary>
  public Field? Field { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Field name in this culture.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public LocalizedField() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public LocalizedField(Domain.Models.LocalizedField localizedFieldModel)
  {
    this.Field = localizedFieldModel.Field == null ? null : new Field(localizedFieldModel.Field);
    this.Culture = localizedFieldModel.Culture == null ? null : new Culture(localizedFieldModel.Culture);
    this.Name = localizedFieldModel.Name;
  }

  /// <inheritdoc/>
  public Domain.Models.LocalizedField ToModel()
  {
    return new Domain.Models.LocalizedField {
      Field = this.Field?.ToModel(),
      Culture = this.Culture?.ToModel(),
      Name = this.Name
    };
  }
}
