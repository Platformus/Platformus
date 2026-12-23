// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Group of variables stored in the database and exposed as an app configuration section (e.g. "Email"), so the
/// variables are available via <c>IConfiguration</c>.
/// </summary>
public class Configuration : IModel<Data.Entities.Configuration, ConfigurationFilter>
{
  /// <summary>
  /// Configuration ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code, also the configuration section name (e.g. "Email").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Sort order. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Variables of the configuration.
  /// </summary>
  public IEnumerable<Variable>? Variables { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Configuration() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Configuration(Data.Entities.Configuration configurationEntity) : this(configurationEntity, mapVariables: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Configuration(Data.Entities.Configuration configurationEntity, bool mapVariables = true)
  {
    this.Id = configurationEntity.Id;
    this.Name = configurationEntity.Name;
    this.Code = configurationEntity.Code;
    this.Position = configurationEntity.Position;
    this.Variables = mapVariables ? configurationEntity.Variables?.Select(v => new Variable(v, mapConfiguration: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.Configuration ToEntity()
  {
    return new Data.Entities.Configuration {
      Id = this.Id,
      Name = this.Name!,
      Code = this.Code!,
      Position = this.Position ?? 0
    };
  }
}
