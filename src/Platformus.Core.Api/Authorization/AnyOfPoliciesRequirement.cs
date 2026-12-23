// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;

namespace Platformus.Core.Api.Authorization;

/// <summary>
/// Requirement that is satisfied if any of the policies is satisfied (each one is evaluated separately,
/// with its own authentication schemes). It is used to extend a policy with other ones without changing it.
/// </summary>
public class AnyOfPoliciesRequirement : IAuthorizationRequirement
{
  /// <summary>
  /// Policies, in the order they are evaluated.
  /// </summary>
  public IReadOnlyList<AuthorizationPolicy> Policies { get; }

  /// <summary>
  /// Creates the requirement.
  /// </summary>
  /// <param name="policies">Policies, in the order they are evaluated.</param>
  public AnyOfPoliciesRequirement(IEnumerable<AuthorizationPolicy> policies)
  {
    this.Policies = policies.ToList();
  }
}
