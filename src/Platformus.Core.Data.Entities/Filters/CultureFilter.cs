// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for cultures. Only the conditions that are set are applied.
/// </summary>
public class CultureFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public StringFilter? Id { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by whether the culture is the default one.
  /// </summary>
  public BooleanFilter? IsDefault { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public CultureFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public CultureFilter(StringFilter? id = null, StringFilter? name = null, BooleanFilter? isDefault = null)
  {
    this.Id = id;
    this.Name = name;
    this.IsDefault = isDefault;
  }
}
