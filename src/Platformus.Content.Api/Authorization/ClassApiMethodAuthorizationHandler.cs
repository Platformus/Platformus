// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Platformus.Content.Api.Extensions;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Core.Api.Caching;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Satisfies <see cref="ClassApiMethodRequirement"/> if the API method is enabled for the class (of the objects API)
/// and the user satisfies the method's policy (anyone is allowed if it has none).
/// The class is taken from the "slug" route value or from the resource (e.g. to check the access to the included
/// related objects).
/// </summary>
public class ClassApiMethodAuthorizationHandler : AuthorizationHandler<ClassApiMethodRequirement>
{
  // Marks the request while the policy of a method is evaluated, so a policy that leads to this handler again doesn't
  // cause an endless loop.
  private const string EvaluatingItemKey = "Platformus.Content.ClassApiMethodPolicy";

  private readonly IAuthorizationPolicyProvider authorizationPolicyProvider;
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly ILogger<ClassApiMethodAuthorizationHandler> logger;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ClassApiMethodAuthorizationHandler(IAuthorizationPolicyProvider authorizationPolicyProvider, IHttpContextAccessor httpContextAccessor, ILogger<ClassApiMethodAuthorizationHandler> logger)
  {
    this.authorizationPolicyProvider = authorizationPolicyProvider;
    this.httpContextAccessor = httpContextAccessor;
    this.logger = logger;
  }

  /// <inheritdoc/>
  protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ClassApiMethodRequirement requirement)
  {
    // The resource is the HTTP context when the endpoints are authorized by the authorization middleware.
    HttpContext? httpContext = context.Resource as HttpContext ?? this.httpContextAccessor.HttpContext;

    if (httpContext == null || httpContext.Items.ContainsKey(EvaluatingItemKey)) return;

    Class? @class = context.Resource as Class;

    // The cache is scoped, so it is resolved from the request services.
    if (@class == null && httpContext.GetRouteValue("slug") is string slug)
      @class = await httpContext.GetClassAsync(httpContext.RequestServices.GetRequiredService<ClassCache>(), slug, httpContext.RequestAborted);

    ClassApiMethod? classApiMethod = @class?.ApiMethods?.FirstOrDefault(am => am.Method == requirement.Method);

    if (classApiMethod == null) return;

    if (string.IsNullOrEmpty(classApiMethod.PolicyName))
    {
      context.Succeed(requirement);
      return;
    }

    AuthorizationPolicy? policy = await this.authorizationPolicyProvider.GetPolicyAsync(classApiMethod.PolicyName);

    // The policy could be removed from the code after it was specified, so the access is denied (not granted) then.
    if (policy == null)
    {
      this.logger.LogWarning("The policy {Policy} of the {Method} API method of the class {Class} is not found, so the access is denied.", classApiMethod.PolicyName, requirement.Method, @class!.Slug);
      return;
    }

    // The response depends on the result (e.g. the included objects of the class), and the policy can check anything
    // besides the permissions of the cache key (e.g. the claims of the app), so it isn't given to the others.
    ContentCache.ExcludeResponse(httpContext);

    // The policy is evaluated the standard way, with its own authentication schemes.
    httpContext.Items[EvaluatingItemKey] = true;

    try
    {
      ClaimsPrincipal? user = await httpContext.EvaluatePolicyAsync(policy, context.Resource);

      // The user of the satisfied policy is kept, so the action gets it (see AnyOfPoliciesAuthorizationHandler).
      if (user != null)
      {
        httpContext.User = user;
        context.Succeed(requirement);
      }
    }

    finally
    {
      httpContext.Items.Remove(EvaluatingItemKey);
    }
  }
}
