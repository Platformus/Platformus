// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters.Raw;

/// <summary>
/// Filter for the raw objects (as they are stored, with the properties). Only the conditions that are set are applied.
/// The objects of the classes are filtered with <see cref="Filters.ObjectFilter"/>.
/// </summary>
public class ObjectFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by class.
  /// </summary>
  public ClassFilter? Class { get; set; }

  /// <summary>
  /// Filters by whether the object is published.
  /// </summary>
  public BooleanFilter? IsPublished { get; set; }

  /// <summary>
  /// Filters by creation time (UTC).
  /// </summary>
  public DateTimeFilter? Created { get; set; }

  /// <summary>
  /// Filters by last change time (UTC).
  /// </summary>
  public DateTimeFilter? Modified { get; set; }

  /// <summary>
  /// Filters by properties (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<PropertyFilter>? Properties { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public ObjectFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public ObjectFilter(IntegerFilter? id = null, ClassFilter? @class = null, BooleanFilter? isPublished = null, DateTimeFilter? created = null, DateTimeFilter? modified = null, EnumerableFilter<PropertyFilter>? properties = null)
  {
    this.Id = id;
    this.Class = @class;
    this.IsPublished = isPublished;
    this.Created = created;
    this.Modified = modified;
    this.Properties = properties;
  }
}
