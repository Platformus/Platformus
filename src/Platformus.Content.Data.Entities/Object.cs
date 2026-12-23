// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Object of a class (e.g. a news article). Its values are stored in the properties.
/// </summary>
public class Object : IEntity<int>
{
  /// <summary>
  /// Object ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the class.
  /// </summary>
  public int ClassId { get; set; }

  /// <summary>
  /// Whether the object is published.
  /// Published objects are available to everyone who can read the class objects, drafts only to the content editors.
  /// </summary>
  public bool IsPublished { get; set; }

  /// <summary>
  /// When the object was created (UTC). It's set by the server and never changed.
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// When the object was last changed (UTC): its values or its publication status. It's set by the server.
  /// </summary>
  public DateTime Modified { get; set; }

  /// <summary>
  /// Class of the object.
  /// </summary>
  public virtual Class? Class { get; set; }

  /// <summary>
  /// Member values of the object.
  /// </summary>
  public virtual ICollection<Property>? Properties { get; set; }
}
