// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Platformus.Core.Api.Authorization;
using Platformus.Core.Shared;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Extensions;

/// <summary>
/// Registration of the permission-based policies.
/// </summary>
public static class AuthorizationOptionsExtensions
{
  /// <summary>
  /// Adds a policy that requires a user authenticated by the Platformus scheme to have any of the permissions.
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="name">Policy name.</param>
  /// <param name="permissionCodes">Permissions, any of them is enough.</param>
  public static void AddPermissionPolicy(this AuthorizationOptions options, string name, params string[] permissionCodes)
  {
    options.AddPolicy(name, p => p.AddAuthenticationSchemes(AuthenticationSchemes.Platformus).RequireAuthenticatedUser().RequireClaim(ClaimTypes.Permission, permissionCodes));
  }

  /// <summary>
  /// Adds the policy to read the DTOs (GET) of a read-only API.
  /// The manage permission includes the view one, so any of them is enough.
  /// </summary>
  /// <typeparam name="TDto">DTO type.</typeparam>
  /// <param name="options">Authorization options.</param>
  /// <param name="viewPermissionCode">Permission to view the DTOs.</param>
  /// <param name="managePermissionCode">Permission to manage the DTOs, includes viewing.</param>
  /// <param name="additionalViewPermissionCodes">
  /// Other permissions to view the DTOs (e.g. when the DTOs of one section are needed in another one).
  /// </param>
  public static void AddRPolicies<TDto>(this AuthorizationOptions options, string viewPermissionCode, string managePermissionCode, params string[] additionalViewPermissionCodes)
    where TDto : IDto
  {
    options.AddPermissionPolicy(PlatformusPolicies.Of<TDto>(HttpMethod.Get), [viewPermissionCode, managePermissionCode, .. additionalViewPermissionCodes]);
  }

  /// <summary>
  /// Adds the policies to read (GET) and change (POST, PUT, PATCH, and DELETE) the DTOs.
  /// The manage permission includes the view one, so any of them is enough to read.
  /// </summary>
  /// <typeparam name="TDto">DTO type.</typeparam>
  /// <param name="options">Authorization options.</param>
  /// <param name="viewPermissionCode">Permission to view the DTOs.</param>
  /// <param name="managePermissionCode">Permission to manage the DTOs, includes viewing.</param>
  /// <param name="additionalViewPermissionCodes">
  /// Other permissions to view, but not change, the DTOs (e.g. when the DTOs of one section are needed in another one).
  /// </param>
  public static void AddCrudPolicies<TDto>(this AuthorizationOptions options, string viewPermissionCode, string managePermissionCode, params string[] additionalViewPermissionCodes)
    where TDto : IDto
  {
    options.AddRPolicies<TDto>(viewPermissionCode, managePermissionCode, additionalViewPermissionCodes);
    options.AddPermissionPolicy(PlatformusPolicies.Of<TDto>(HttpMethod.Post), managePermissionCode);
    options.AddPermissionPolicy(PlatformusPolicies.Of<TDto>(HttpMethod.Put), managePermissionCode);
    options.AddPermissionPolicy(PlatformusPolicies.Of<TDto>(HttpMethod.Patch), managePermissionCode);
    options.AddPermissionPolicy(PlatformusPolicies.Of<TDto>(HttpMethod.Delete), managePermissionCode);
  }

  /// <summary>
  /// Extends the policy of an HTTP method of the DTO controller with a new one.
  /// The request is allowed if the existing policy or the other one is satisfied.
  /// The existing policy isn't changed, so it keeps working as before.
  /// </summary>
  /// <typeparam name="TDto">DTO type. The policy name is taken from its <see cref="AuthorizedOnlyAttribute"/>.</typeparam>
  /// <param name="options">Authorization options.</param>
  /// <param name="httpMethod">HTTP method.</param>
  /// <param name="configurePolicy">Configures the new policy (e.g. its authentication schemes and requirements).</param>
  public static void ExtendPolicy<TDto>(this AuthorizationOptions options, HttpMethod httpMethod, Action<AuthorizationPolicyBuilder> configurePolicy)
    where TDto : IDto
  {
    options.ExtendPolicy(PlatformusPolicies.Of<TDto>(httpMethod), configurePolicy);
  }

  /// <summary>
  /// Extends the policy of an HTTP method of the DTO controller with another registered one.
  /// The request is allowed if the existing policy or the other one is satisfied.
  /// The existing policy isn't changed, so it keeps working as before.
  /// </summary>
  /// <typeparam name="TDto">DTO type. The policy name is taken from its <see cref="AuthorizedOnlyAttribute"/>.</typeparam>
  /// <param name="options">Authorization options.</param>
  /// <param name="httpMethod">HTTP method.</param>
  /// <param name="policyName">Other policy name. It must be registered before.</param>
  public static void ExtendPolicy<TDto>(this AuthorizationOptions options, HttpMethod httpMethod, string policyName)
    where TDto : IDto
  {
    options.ExtendPolicy(PlatformusPolicies.Of<TDto>(httpMethod), policyName);
  }

  /// <summary>
  /// Extends the policy with a new one.
  /// The request is allowed if the existing policy or the other one is satisfied.
  /// The existing policy isn't changed, so it keeps working as before.
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="name">Policy to extend.</param>
  /// <param name="configurePolicy">Configures the new policy (e.g. its authentication schemes and requirements).</param>
  /// <exception cref="InvalidOperationException">The policy isn't registered.</exception>
  public static void ExtendPolicy(this AuthorizationOptions options, string name, Action<AuthorizationPolicyBuilder> configurePolicy)
  {
    AuthorizationPolicyBuilder builder = new AuthorizationPolicyBuilder();

    configurePolicy(builder);
    options.ExtendPolicy(name, builder.Build());
  }

  /// <summary>
  /// Extends the policy with another registered one.
  /// The request is allowed if the existing policy or the other one is satisfied.
  /// The existing policy isn't changed, so it keeps working as before.
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="name">Policy to extend.</param>
  /// <param name="policyName">Other policy name. It must be registered before.</param>
  /// <exception cref="InvalidOperationException">One of the policies isn't registered.</exception>
  public static void ExtendPolicy(this AuthorizationOptions options, string name, string policyName)
  {
    AuthorizationPolicy policy = options.GetPolicy(policyName)
      ?? throw new InvalidOperationException($"Policy '{policyName}' is not found, so policy '{name}' can't be extended with it (it must be registered before).");

    options.ExtendPolicy(name, policy);
  }

  /// <summary>
  /// Extends the policies with the same new one
  /// (see <see cref="ExtendPolicy(AuthorizationOptions, string, Action{AuthorizationPolicyBuilder})"/>).
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="names">Policies to extend.</param>
  /// <param name="configurePolicy">Configures the new policy (e.g. its authentication schemes and requirements).</param>
  /// <exception cref="InvalidOperationException">One of the policies isn't registered.</exception>
  public static void ExtendPolicies(this AuthorizationOptions options, IEnumerable<string> names, Action<AuthorizationPolicyBuilder> configurePolicy)
  {
    AuthorizationPolicyBuilder builder = new AuthorizationPolicyBuilder();

    configurePolicy(builder);

    AuthorizationPolicy policy = builder.Build();

    foreach (string name in names)
      options.ExtendPolicy(name, policy);
  }

  /// <summary>
  /// Extends the policies with the same registered one
  /// (see <see cref="ExtendPolicy(AuthorizationOptions, string, string)"/>).
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="names">Policies to extend.</param>
  /// <param name="policyName">Other policy name. It must be registered before.</param>
  /// <exception cref="InvalidOperationException">One of the policies isn't registered.</exception>
  public static void ExtendPolicies(this AuthorizationOptions options, IEnumerable<string> names, string policyName)
  {
    foreach (string name in names)
      options.ExtendPolicy(name, policyName);
  }

  // Replaces the policy with the one that is satisfied if any of the policies (the existing one or the new one) is satisfied.
  private static void ExtendPolicy(this AuthorizationOptions options, string name, AuthorizationPolicy policy)
  {
    AuthorizationPolicy existingPolicy = options.GetPolicy(name)
      ?? throw new InvalidOperationException($"Policy '{name}' is not found, so there is nothing to extend (it must be registered before).");

    // An already extended policy gets one more policy in its list, instead of wrapping it once again.
    List<AuthorizationPolicy> policies = existingPolicy.Requirements.Count == 1 && existingPolicy.Requirements[0] is AnyOfPoliciesRequirement anyOfPoliciesRequirement
      ? [.. anyOfPoliciesRequirement.Policies, policy]
      : [existingPolicy, policy];

    // The schemes of all the policies are specified, so the response is 401 if the user isn't authenticated by any of
    // them, 403 otherwise.
    options.AddPolicy(
      name,
      new AuthorizationPolicyBuilder()
        .AddAuthenticationSchemes(policies.SelectMany(p => p.AuthenticationSchemes).Distinct().ToArray())
        .AddRequirements(new AnyOfPoliciesRequirement(policies))
        .Build()
    );
  }
}
