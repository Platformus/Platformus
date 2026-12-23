// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters.Raw;
using Platformus.Core.Domain.Models;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Value of an object member. It is stored in one of the value properties, depending on the member type.
/// </summary>
public class Property : IModel<Data.Entities.Property, PropertyFilter>
{
  /// <summary>
  /// Property ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Object the property belongs to.
  /// </summary>
  public Object? Object { get; set; }

  /// <summary>
  /// Member the property is a value of.
  /// </summary>
  public Member? Member { get; set; }

  /// <summary>
  /// Value of a number or Boolean flag (0 or 1) member. For relations, the position of the related object.
  /// </summary>
  public decimal? DecimalValue { get; set; }

  /// <summary>
  /// Value of a text or HTML member, unless the member is localizable.
  /// </summary>
  public string? StringValue { get; set; }

  /// <summary>
  /// Value of a date or date-time member (without a time zone).
  /// </summary>
  public DateTime? DateTimeValue { get; set; }

  /// <summary>
  /// ID of the related object (relation members only, one property per related object).
  /// </summary>
  public int? ObjectValueId { get; set; }

  /// <summary>
  /// ID of the file of an image or file member, unless the member is localizable.
  /// </summary>
  public string? FileValueId { get; set; }

  /// <summary>
  /// Related object of a relation member (if it's included, without its properties).
  /// </summary>
  public Object? ObjectValue { get; set; }

  /// <summary>
  /// File of an image or file member (if it's included).
  /// </summary>
  public Core.Domain.Models.File? FileValue { get; set; }

  /// <summary>
  /// Localizations (the value in each culture, localizable members only).
  /// </summary>
  public IEnumerable<LocalizedProperty>? LocalizedProperties { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Property() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Property(Data.Entities.Property propertyEntity) : this(propertyEntity, mapObject: true, mapMember: true, mapLocalizedProperties: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Property(Data.Entities.Property propertyEntity, bool mapObject = true, bool mapMember = true, bool mapLocalizedProperties = true)
  {
    this.Id = propertyEntity.Id;
    this.Object = mapObject ? propertyEntity.Object == null ? new Object { Id = propertyEntity.ObjectId } : new Object(propertyEntity.Object, mapProperties: false) : null;
    this.Member = mapMember ? propertyEntity.Member == null ? new Member { Id = propertyEntity.MemberId } : new Member(propertyEntity.Member, mapProperties: false) : null;
    this.DecimalValue = propertyEntity.DecimalValue;
    this.StringValue = propertyEntity.StringValue;
    this.DateTimeValue = propertyEntity.DateTimeValue;
    this.ObjectValueId = propertyEntity.ObjectValueId;
    this.FileValueId = propertyEntity.FileValueId;
    this.ObjectValue = propertyEntity.ObjectValue == null ? null : new Object(propertyEntity.ObjectValue, mapProperties: false);
    this.FileValue = propertyEntity.FileValue == null ? null : new Core.Domain.Models.File(propertyEntity.FileValue);
    this.LocalizedProperties = mapLocalizedProperties ? propertyEntity.LocalizedProperties?.Select(lp => new LocalizedProperty(lp, mapProperty: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included, other related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.Property ToEntity()
  {
    return new Data.Entities.Property {
      Id = this.Id,
      ObjectId = this.Object?.Id ?? 0,
      MemberId = this.Member?.Id ?? 0,
      DecimalValue = this.DecimalValue,
      StringValue = this.StringValue,
      DateTimeValue = this.DateTimeValue,
      ObjectValueId = this.ObjectValueId,
      FileValueId = this.FileValueId,
      LocalizedProperties = this.LocalizedProperties?.Select(lp => lp.ToEntity()).ToList()
    };
  }

  /// <summary>
  /// Returns the localization for the current culture, adding an empty one if it is missing.
  /// </summary>
  public LocalizedProperty Localized()
  {
    return this.Localized(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedProperties"/> if it is missing.
  /// </summary>
  public LocalizedProperty Localized(string cultureId)
  {
    LocalizedProperty? localizedProperty = this.LocalizedProperties?.FirstOrDefault(lp => lp.Culture?.Id == cultureId);

    if (localizedProperty != null)
      return localizedProperty;

    localizedProperty = new LocalizedProperty { Culture = new Culture { Id = cultureId } };
    this.LocalizedProperties = (this.LocalizedProperties ?? Enumerable.Empty<LocalizedProperty>()).Append(localizedProperty).ToList();
    return localizedProperty;
  }
}
