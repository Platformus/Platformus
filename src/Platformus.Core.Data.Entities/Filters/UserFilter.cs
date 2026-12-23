// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for users. Only the conditions that are set are applied.
/// </summary>
public class UserFilter : IFilter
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
  /// Filters by creation time.
  /// </summary>
  public DateTimeFilter? Created { get; set; }

  /// <summary>
  /// Filters by credentials (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<CredentialFilter>? Credentials { get; set; }

  /// <summary>
  /// Filters by user roles (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<UserRoleFilter>? UserRoles { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public UserFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public UserFilter(IntegerFilter? id = null, StringFilter? name = null, DateTimeFilter? created = null, EnumerableFilter<CredentialFilter>? credentials = null, EnumerableFilter<UserRoleFilter>? userRoles = null)
  {
    this.Id = id;
    this.Name = name;
    this.Created = created;
    this.Credentials = credentials;
    this.UserRoles = userRoles;
  }
}
