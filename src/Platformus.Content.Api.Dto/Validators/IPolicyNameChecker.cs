// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Checks if an authorization policy is registered. It's implemented by the API (the policies are registered there),
/// so the validators that use it check the policies only on the server side.
/// </summary>
public interface IPolicyNameChecker
{
  /// <summary>
  /// Checks if the authorization policy is registered.
  /// </summary>
  /// <param name="policyName">Name of the policy.</param>
  /// <returns><c>true</c> if the policy is registered; otherwise, <c>false</c>.</returns>
  Task<bool> ExistsAsync(string policyName);
}
