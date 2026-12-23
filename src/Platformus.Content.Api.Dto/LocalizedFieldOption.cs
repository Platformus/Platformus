// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Field option localization for one culture. It's a part of the option, so it's changed with it (it has no API of its own).
/// </summary>
public class LocalizedFieldOption : IDto<Domain.Models.LocalizedFieldOption>
{
  /// <summary>
  /// Localized option.
  /// </summary>
  public FieldOption? FieldOption { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Option value in this culture.
  /// </summary>
  public string? Value { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public LocalizedFieldOption() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public LocalizedFieldOption(Domain.Models.LocalizedFieldOption localizedFieldOptionModel)
  {
    this.FieldOption = localizedFieldOptionModel.FieldOption == null ? null : new FieldOption(localizedFieldOptionModel.FieldOption);
    this.Culture = localizedFieldOptionModel.Culture == null ? null : new Culture(localizedFieldOptionModel.Culture);
    this.Value = localizedFieldOptionModel.Value;
  }

  /// <inheritdoc/>
  public Domain.Models.LocalizedFieldOption ToModel()
  {
    return new Domain.Models.LocalizedFieldOption {
      FieldOption = this.FieldOption?.ToModel(),
      Culture = this.Culture?.ToModel(),
      Value = this.Value
    };
  }
}
