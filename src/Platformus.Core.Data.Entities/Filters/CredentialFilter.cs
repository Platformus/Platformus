// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for credentials. Only the conditions that are set are applied.
/// </summary>
public class CredentialFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by user.
  /// </summary>
  public UserFilter? User { get; set; }

  /// <summary>
  /// Filters by credential type.
  /// </summary>
  public CredentialTypeFilter? CredentialType { get; set; }

  /// <summary>
  /// Filters by identifier.
  /// </summary>
  public StringFilter? Identifier { get; set; }

  /// <summary>
  /// Filters by extra data.
  /// </summary>
  public StringFilter? Extra { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public CredentialFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public CredentialFilter(IntegerFilter? id = null, UserFilter? user = null, CredentialTypeFilter? credentialType = null, StringFilter? identifier = null, StringFilter? extra = null)
  {
    this.Id = id;
    this.User = user;
    this.CredentialType = credentialType;
    this.Identifier = identifier;
    this.Extra = extra;
  }
}
