// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Class member, i.e. a property its objects have (e.g. the news article title).
/// </summary>
public class Member : IModel<Data.Entities.Member, MemberFilter>
{
  /// <summary>
  /// Member ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Class the member belongs to.
  /// </summary>
  public Class? Class { get; set; }

  /// <summary>
  /// Display name (e.g. "Title").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Code, unique within the class and used in code (e.g. "Title").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// ID of the member type (e.g. "singleLinePlainText", see <c>MemberTypes</c>).
  /// </summary>
  public string? MemberTypeId { get; set; }

  /// <summary>
  /// Type-specific parameters as a JSON object (e.g. {"isRequired":true,"maxLength":64}).
  /// </summary>
  public string? Parameters { get; set; }

  /// <summary>
  /// Whether the values differ per culture (they are stored in the localized properties then).
  /// Only string members can be localizable.
  /// </summary>
  public bool IsLocalizable { get; set; }

  /// <summary>
  /// Whether the values are the object titles (e.g. in the related object selectors).
  /// A class has one such member at most.
  /// </summary>
  public bool IsTitle { get; set; }

  /// <summary>
  /// Whether the member is shown as a column in the admin panel object list.
  /// </summary>
  public bool IsShownInList { get; set; }

  /// <summary>
  /// Whether the objects can be filtered by this member in the admin panel.
  /// </summary>
  public bool IsFilterable { get; set; }

  /// <summary>
  /// Sort order within the class. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Values of the member in the objects.
  /// </summary>
  public IEnumerable<Property>? Properties { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Member() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Member(Data.Entities.Member memberEntity) : this(memberEntity, mapClass: true, mapProperties: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Member(Data.Entities.Member memberEntity, bool mapClass = true, bool mapProperties = true)
  {
    this.Id = memberEntity.Id;
    this.Class = mapClass ? memberEntity.Class == null ? new Class { Id = memberEntity.ClassId } : new Class(memberEntity.Class, mapMembers: false) : null;
    this.Name = memberEntity.Name;
    this.Code = memberEntity.Code;
    this.MemberTypeId = memberEntity.MemberTypeId;
    this.Parameters = memberEntity.Parameters;
    this.IsLocalizable = memberEntity.IsLocalizable;
    this.IsTitle = memberEntity.IsTitle;
    this.IsShownInList = memberEntity.IsShownInList;
    this.IsFilterable = memberEntity.IsFilterable;
    this.Position = memberEntity.Position;
    this.Properties = mapProperties ? memberEntity.Properties?.Select(p => new Property(p, mapObject: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.Member ToEntity()
  {
    return new Data.Entities.Member {
      Id = this.Id,
      ClassId = this.Class?.Id ?? 0,
      Name = this.Name!,
      Code = this.Code!,
      MemberTypeId = this.MemberTypeId!,
      Parameters = this.Parameters,
      IsLocalizable = this.IsLocalizable,
      IsTitle = this.IsTitle,
      IsShownInList = this.IsShownInList,
      IsFilterable = this.IsFilterable,
      Position = this.Position ?? 0
    };
  }
}
