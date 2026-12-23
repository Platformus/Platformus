// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Content.Filters;

namespace Platformus.Content.Domain.Models;

/// <summary>
/// HTTP method of the content API enabled for a class.
/// </summary>
public class ClassApiMethod : IModel<Data.Entities.ClassApiMethod, ClassApiMethodFilter>
{
  /// <summary>
  /// Class the method is enabled for.
  /// </summary>
  public Class? Class { get; set; }

  /// <summary>
  /// HTTP method (e.g. "GET").
  /// </summary>
  public string? Method { get; set; }

  /// <summary>
  /// Authorization policy the API users must satisfy (anyone is allowed if not set).
  /// Admin panel users are allowed by their permissions anyway.
  /// </summary>
  public string? PolicyName { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public ClassApiMethod() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public ClassApiMethod(Data.Entities.ClassApiMethod classApiMethodEntity) : this(classApiMethodEntity, mapClass: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public ClassApiMethod(Data.Entities.ClassApiMethod classApiMethodEntity, bool mapClass = true)
  {
    this.Class = mapClass ? classApiMethodEntity.Class == null ? new Class { Id = classApiMethodEntity.ClassId } : new Class(classApiMethodEntity.Class, mapMembers: false, mapObjects: false) : null;
    this.Method = classApiMethodEntity.Method;
    this.PolicyName = classApiMethodEntity.PolicyName;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.ClassApiMethod ToEntity()
  {
    return new Data.Entities.ClassApiMethod {
      ClassId = this.Class?.Id ?? 0,
      Method = this.Method!,
      PolicyName = this.PolicyName
    };
  }
}
