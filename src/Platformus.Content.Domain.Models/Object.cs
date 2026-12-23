// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters.Raw;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// Object of a class (e.g. a news article). Its values are stored in the properties.
/// </summary>
public class Object : IModel<Data.Entities.Object, ObjectFilter>
{
  /// <summary>
  /// Object ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Class of the object.
  /// </summary>
  public Class? Class { get; set; }

  /// <summary>
  /// Whether the object is published.
  /// Published objects are available to everyone who can read the class objects, drafts only to the content editors.
  /// </summary>
  public bool IsPublished { get; set; }

  /// <summary>
  /// When the object was created (UTC). It's set by the object service and never changed.
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// When the object was last changed (UTC): its values or its publication status. It's set by the object service.
  /// </summary>
  public DateTime Modified { get; set; }

  /// <summary>
  /// Member values of the object.
  /// </summary>
  public IEnumerable<Property>? Properties { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Object() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Object(Data.Entities.Object objectEntity) : this(objectEntity, mapClass: true, mapProperties: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Object(Data.Entities.Object objectEntity, bool mapClass = true, bool mapProperties = true)
  {
    this.Id = objectEntity.Id;
    this.Class = mapClass ? objectEntity.Class == null ? new Class { Id = objectEntity.ClassId } : new Class(objectEntity.Class, mapObjects: false) : null;
    this.IsPublished = objectEntity.IsPublished;
    this.Created = objectEntity.Created;
    this.Modified = objectEntity.Modified;
    this.Properties = mapProperties ? objectEntity.Properties?.Select(p => new Property(p, mapObject: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Properties are included, the class is referenced by ID only.
  /// </remarks>
  public Data.Entities.Object ToEntity()
  {
    return new Data.Entities.Object {
      Id = this.Id,
      ClassId = this.Class?.Id ?? 0,
      IsPublished = this.IsPublished,
      Created = this.Created,
      Modified = this.Modified,
      Properties = this.Properties?.Select(p => p.ToEntity()).ToList(),
    };
  }
}
