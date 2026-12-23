// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Value of an object member. It is stored in one of the value properties, depending on the member type.
/// </summary>
public class Property : IEntity<int>
{
  /// <summary>
  /// Property ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the object.
  /// </summary>
  public int ObjectId { get; set; }

  /// <summary>
  /// ID of the member.
  /// </summary>
  public int MemberId { get; set; }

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
  /// ID of the file of an image or file member, unless the member is localizable. It becomes null if the file is deleted.
  /// </summary>
  public string? FileValueId { get; set; }

  /// <summary>
  /// Object the property belongs to.
  /// </summary>
  public virtual Object? Object { get; set; }

  /// <summary>
  /// Member the property is a value of.
  /// </summary>
  public virtual Member? Member { get; set; }

  /// <summary>
  /// Related object (relation members only).
  /// </summary>
  public virtual Object? ObjectValue { get; set; }

  /// <summary>
  /// File of an image or file member.
  /// </summary>
  public virtual Core.Data.Entities.File? FileValue { get; set; }

  /// <summary>
  /// Localizations (the value in each culture, localizable members only).
  /// </summary>
  public virtual ICollection<LocalizedProperty>? LocalizedProperties { get; set; }
}
