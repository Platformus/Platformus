// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for configurations. Only the conditions that are set are applied.
/// </summary>
public class ConfigurationFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by code.
  /// </summary>
  public StringFilter? Code { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by variables (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<VariableFilter>? Variables { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public ConfigurationFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public ConfigurationFilter(IntegerFilter? id = null, StringFilter? name = null, StringFilter? code = null, IntegerFilter? position = null, EnumerableFilter<VariableFilter>? variables = null)
  {
    this.Id = id;
    this.Name = name;
    this.Code = code;
    this.Position = position;
    this.Variables = variables;
  }
}
