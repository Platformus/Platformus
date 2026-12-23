// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Configuration variable, available in the app configuration under the "{configuration code}:{variable code}" key
/// (e.g. "Email:SmtpServer").
/// </summary>
public class Variable : IModel<Data.Entities.Variable, VariableFilter>
{
  /// <summary>
  /// Variable ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Configuration the variable belongs to.
  /// </summary>
  public Configuration? Configuration { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Code, unique within the configuration (e.g. "SmtpServer").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Value of the variable.
  /// </summary>
  public string? Value { get; set; }

  /// <summary>
  /// Sort order within the configuration. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Variable() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Variable(Data.Entities.Variable variableEntity) : this(variableEntity, mapConfiguration: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Variable(Data.Entities.Variable variableEntity, bool mapConfiguration = true)
  {
    this.Id = variableEntity.Id;
    this.Configuration = mapConfiguration ? variableEntity.Configuration == null ? new Configuration { Id = variableEntity.ConfigurationId } : new Configuration(variableEntity.Configuration, mapVariables: false) : null;
    this.Name = variableEntity.Name;
    this.Code = variableEntity.Code;
    this.Value = variableEntity.Value;
    this.Position = variableEntity.Position;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.Variable ToEntity()
  {
    return new Data.Entities.Variable {
      Id = this.Id,
      ConfigurationId = this.Configuration?.Id ?? 0,
      Name = this.Name!,
      Code = this.Code!,
      Value = this.Value,
      Position = this.Position ?? 0
    };
  }
}
