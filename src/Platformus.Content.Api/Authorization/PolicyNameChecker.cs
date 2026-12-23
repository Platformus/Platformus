// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Platformus.Content.Api.Dto.Validators;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Checks whether an authorization policy is registered, using the policy provider.
/// </summary>
public class PolicyNameChecker : IPolicyNameChecker
{
  private readonly IAuthorizationPolicyProvider authorizationPolicyProvider;

  /// <summary>
  /// Creates the checker.
  /// </summary>
  public PolicyNameChecker(IAuthorizationPolicyProvider authorizationPolicyProvider)
  {
    this.authorizationPolicyProvider = authorizationPolicyProvider;
  }

  /// <inheritdoc/>
  public async Task<bool> ExistsAsync(string policyName)
  {
    return await this.authorizationPolicyProvider.GetPolicyAsync(policyName) != null;
  }
}
