// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for credential types. Only the conditions that are set are applied.
/// </summary>
public class CredentialTypeFilter : IFilter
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
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Filters by credentials (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<CredentialFilter>? Credentials { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public CredentialTypeFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public CredentialTypeFilter(StringFilter? id = null, StringFilter? name = null, IntegerFilter? position = null, EnumerableFilter<CredentialFilter>? credentials = null)
  {
    this.Id = id;
    this.Name = name;
    this.Position = position;
    this.Credentials = credentials;
  }
}
