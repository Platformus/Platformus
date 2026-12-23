// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Platformus.Core.Api.Authorization;

/// <summary>
/// Satisfies <see cref="AnyOfPoliciesRequirement"/> if any of its policies is satisfied.
/// Each policy is evaluated the standard way, as if it were the only one: the user is authenticated by the policy's own
/// schemes, so the claims of different schemes are never mixed.
/// A policy without schemes gets the user authenticated by the default scheme (as it would without being extended), not
/// by the schemes of the other policies.
/// </summary>
public class AnyOfPoliciesAuthorizationHandler : AuthorizationHandler<AnyOfPoliciesRequirement>
{
  private readonly IAuthenticationSchemeProvider authenticationSchemeProvider;
  private readonly IHttpContextAccessor httpContextAccessor;

  // The policy evaluator is not injected, as it depends on the authorization handlers (this one included) through the
  // authorization service, so it is resolved from the request services when it is needed.

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public AnyOfPoliciesAuthorizationHandler(IAuthenticationSchemeProvider authenticationSchemeProvider, IHttpContextAccessor httpContextAccessor)
  {
    this.authenticationSchemeProvider = authenticationSchemeProvider;
    this.httpContextAccessor = httpContextAccessor;
  }

  /// <inheritdoc/>
  protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AnyOfPoliciesRequirement requirement)
  {
    // The resource is the HTTP context when the endpoints are authorized by the authorization middleware.
    HttpContext? httpContext = context.Resource as HttpContext ?? this.httpContextAccessor.HttpContext;

    if (httpContext == null) return;

    IPolicyEvaluator policyEvaluator = httpContext.RequestServices.GetRequiredService<IPolicyEvaluator>();
    ClaimsPrincipal user = httpContext.User;
    ClaimsPrincipal? defaultUser = null;

    foreach (AuthorizationPolicy policy in requirement.Policies)
    {
      // A policy with the schemes authenticates the user by them (replacing the current one). A policy without them
      // uses the current user, which is authenticated by the schemes of all the policies at this point (they are
      // merged), so it gets the user of the default scheme instead.
      httpContext.User = policy.AuthenticationSchemes.Count > 0 ? user : defaultUser ??= await this.GetDefaultUserAsync(httpContext);

      AuthenticateResult authenticateResult = await policyEvaluator.AuthenticateAsync(policy, httpContext);
      PolicyAuthorizationResult authorizeResult = await policyEvaluator.AuthorizeAsync(policy, authenticateResult, httpContext, context.Resource);

      // The user authenticated by the satisfied policy is kept, so the action gets it.
      if (authorizeResult.Succeeded)
      {
        context.Succeed(requirement);
        return;
      }
    }

    httpContext.User = user;
  }

  // Gets the user authenticated by the default scheme (or an anonymous one if there is no default scheme or the
  // authentication fails).
  private async Task<ClaimsPrincipal> GetDefaultUserAsync(HttpContext httpContext)
  {
    AuthenticationScheme? defaultScheme = await this.authenticationSchemeProvider.GetDefaultAuthenticateSchemeAsync();

    if (defaultScheme != null)
    {
      AuthenticateResult authenticateResult = await httpContext.AuthenticateAsync(defaultScheme.Name);

      if (authenticateResult.Succeeded)
        return authenticateResult.Principal;
    }

    return new ClaimsPrincipal(new ClaimsIdentity());
  }
}
