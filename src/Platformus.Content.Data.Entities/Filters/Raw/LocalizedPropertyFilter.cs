// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters.Raw;

/// <summary>
/// Filter for property localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedPropertyFilter : IFilter
{
  /// <summary>
  /// Filters by property.
  /// </summary>
  public PropertyFilter? Property { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Filters by string value.
  /// </summary>
  public StringFilter? StringValue { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedPropertyFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedPropertyFilter(PropertyFilter? property = null, CultureFilter? culture = null, StringFilter? stringValue = null)
  {
    this.Property = property;
    this.Culture = culture;
    this.StringValue = stringValue;
  }
}
