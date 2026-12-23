// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Class member, i.e. a property its objects have (e.g. the news article title).
/// </summary>
public class Member : IEntity<int>
{
  /// <summary>
  /// Member ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the class.
  /// </summary>
  public int ClassId { get; set; }

  /// <summary>
  /// Display name (e.g. "Title").
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Code, unique within the class and used in code (e.g. "Title").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// ID of the member type (e.g. "singleLinePlainText", see <c>MemberTypes</c>). The types live in the code only, so
  /// it isn't a foreign key.
  /// </summary>
  public string MemberTypeId { get; set; } = null!;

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
  /// Sort order within the class.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Class the member belongs to.
  /// </summary>
  public virtual Class? Class { get; set; }

  /// <summary>
  /// Values of the member in the objects.
  /// </summary>
  public virtual ICollection<Property>? Properties { get; set; }
}
