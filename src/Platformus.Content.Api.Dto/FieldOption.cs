// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Option to choose from in a radio button or drop-down list field.
/// </summary>
[Magicalized("/api/v1/field-options")]
[AuthorizedOnly($"{nameof(FieldOption)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(FieldOption)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(FieldOption)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(FieldOption)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(FieldOption)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class FieldOption : IDto<Domain.Models.FieldOption>
{
  /// <summary>
  /// Option ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Field the option belongs to.
  /// </summary>
  public Field? Field { get; set; }

  /// <summary>
  /// Sort order within the field. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Localizations (the option value in each culture).
  /// </summary>
  public IEnumerable<LocalizedFieldOption>? LocalizedFieldOptions { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public FieldOption() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public FieldOption(Domain.Models.FieldOption fieldOptionModel)
  {
    this.Id = fieldOptionModel.Id;
    this.Field = fieldOptionModel.Field == null ? null : new Field(fieldOptionModel.Field);
    this.Position = fieldOptionModel.Position;
    this.LocalizedFieldOptions = fieldOptionModel.LocalizedFieldOptions?.Select(lfo => new LocalizedFieldOption(lfo)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included.
  /// </remarks>
  public Domain.Models.FieldOption ToModel()
  {
    return new Domain.Models.FieldOption {
      Id = this.Id,
      Field = this.Field?.ToModel(),
      Position = this.Position,
      LocalizedFieldOptions = this.LocalizedFieldOptions?.Select(lfo => lfo.ToModel()),
    };
  }

  /// <summary>
  /// Returns the localization for the current culture, adding an empty one if it is missing.
  /// </summary>
  public LocalizedFieldOption Localized()
  {
    return this.Localized(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedFieldOptions"/> if it is missing.
  /// </summary>
  public LocalizedFieldOption Localized(string cultureId)
  {
    LocalizedFieldOption? localizedFieldOption = this.LocalizedFieldOptions?.FirstOrDefault(lfo => lfo.Culture?.Id == cultureId);

    if (localizedFieldOption != null)
      return localizedFieldOption;

    localizedFieldOption = new LocalizedFieldOption { Culture = new Culture { Id = cultureId } };
    this.LocalizedFieldOptions = (this.LocalizedFieldOptions ?? Enumerable.Empty<LocalizedFieldOption>()).Append(localizedFieldOption).ToList();
    return localizedFieldOption;
  }
}
