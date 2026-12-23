// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for content API methods enabled for classes. Only the conditions that are set are applied.
/// </summary>
public class ClassApiMethodFilter : IFilter
{
  /// <summary>
  /// Filters by class.
  /// </summary>
  public ClassFilter? Class { get; set; }

  /// <summary>
  /// Filters by method.
  /// </summary>
  public StringFilter? Method { get; set; }

  /// <summary>
  /// Filters by policy name.
  /// </summary>
  public StringFilter? PolicyName { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public ClassApiMethodFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public ClassApiMethodFilter(ClassFilter? @class = null, StringFilter? method = null, StringFilter? policyName = null)
  {
    this.Class = @class;
    this.Method = method;
    this.PolicyName = policyName;
  }
}
