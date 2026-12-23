// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Field localization for one culture.
/// </summary>
public class LocalizedField : IModel<Data.Entities.LocalizedField, LocalizedFieldFilter>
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
  /// Creates an empty model.
  /// </summary>
  public LocalizedField() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedField(Data.Entities.LocalizedField localizedFieldEntity) : this(localizedFieldEntity, mapField: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedField(Data.Entities.LocalizedField localizedFieldEntity, bool mapField = true, bool mapCulture = true)
  {
    this.Field = mapField ? localizedFieldEntity.Field == null ? new Field { Id = localizedFieldEntity.FieldId } : new Field(localizedFieldEntity.Field, mapLocalizedFields: false) : null;
    this.Culture = mapCulture ? localizedFieldEntity.Culture == null ? new Culture { Id = localizedFieldEntity.CultureId } : new Culture(localizedFieldEntity.Culture) : null;
    this.Name = localizedFieldEntity.Name;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedField ToEntity()
  {
    return new Data.Entities.LocalizedField {
      FieldId = this.Field?.Id ?? 0,
      CultureId = this.Culture!.Id,
      Name = this.Name!
    };
  }
}
