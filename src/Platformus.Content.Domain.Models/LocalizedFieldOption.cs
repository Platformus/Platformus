// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Field option localization for one culture.
/// </summary>
public class LocalizedFieldOption : IModel<Data.Entities.LocalizedFieldOption, LocalizedFieldOptionFilter>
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
  /// Creates an empty model.
  /// </summary>
  public LocalizedFieldOption() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedFieldOption(Data.Entities.LocalizedFieldOption localizedFieldOptionEntity) : this(localizedFieldOptionEntity, mapFieldOption: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedFieldOption(Data.Entities.LocalizedFieldOption localizedFieldOptionEntity, bool mapFieldOption = true, bool mapCulture = true)
  {
    this.FieldOption = mapFieldOption ? localizedFieldOptionEntity.FieldOption == null ? new FieldOption { Id = localizedFieldOptionEntity.FieldOptionId } : new FieldOption(localizedFieldOptionEntity.FieldOption, mapLocalizedFieldOptions: false) : null;
    this.Culture = mapCulture ? localizedFieldOptionEntity.Culture == null ? new Culture { Id = localizedFieldOptionEntity.CultureId } : new Culture(localizedFieldOptionEntity.Culture) : null;
    this.Value = localizedFieldOptionEntity.Value;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedFieldOption ToEntity()
  {
    return new Data.Entities.LocalizedFieldOption {
      FieldOptionId = this.FieldOption?.Id ?? 0,
      CultureId = this.Culture!.Id,
      Value = this.Value!
    };
  }
}
