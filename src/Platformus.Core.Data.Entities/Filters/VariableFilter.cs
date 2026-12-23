// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for variables. Only the conditions that are set are applied.
/// </summary>
public class VariableFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by configuration.
  /// </summary>
  public ConfigurationFilter? Configuration { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by value.
  /// </summary>
  public StringFilter? Value { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public VariableFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public VariableFilter(IntegerFilter? id = null, ConfigurationFilter? configuration = null, StringFilter? name = null, StringFilter? code = null, StringFilter? value = null, IntegerFilter? position = null)
  {
    this.Id = id;
    this.Configuration = configuration;
    this.Name = name;
    this.Code = code;
    this.Value = value;
    this.Position = position;
  }
}
