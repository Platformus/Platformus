// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters.Raw;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Property value localization for one culture (localizable members only).
/// </summary>
public class LocalizedProperty : IModel<Data.Entities.LocalizedProperty, LocalizedPropertyFilter>
{
  /// <summary>
  /// Localized property.
  /// </summary>
  public Property? Property { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Property value in this culture.
  /// </summary>
  public string? StringValue { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public LocalizedProperty() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedProperty(Data.Entities.LocalizedProperty localizedPropertyEntity) : this(localizedPropertyEntity, mapProperty: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedProperty(Data.Entities.LocalizedProperty localizedPropertyEntity, bool mapProperty = true, bool mapCulture = true)
  {
    this.Property = mapProperty ? localizedPropertyEntity.Property == null ? new Property { Id = localizedPropertyEntity.PropertyId } : new Property(localizedPropertyEntity.Property, mapLocalizedProperties: false) : null;
    this.Culture = mapCulture ? localizedPropertyEntity.Culture == null ? new Culture { Id = localizedPropertyEntity.CultureId } : new Culture(localizedPropertyEntity.Culture) : null;
    this.StringValue = localizedPropertyEntity.StringValue;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedProperty ToEntity()
  {
    return new Data.Entities.LocalizedProperty {
      PropertyId = this.Property?.Id ?? 0,
      CultureId = this.Culture!.Id,
      StringValue = this.StringValue
    };
  }
}
