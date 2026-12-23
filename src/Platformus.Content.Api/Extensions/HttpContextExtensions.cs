// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace Platformus.Content.Api.Extensions;

/// <summary>
/// Extensions of <see cref="HttpContext"/>: the per-request caching of the classes and the evaluation of the policies
/// of the objects API.
/// </summary>
public static class HttpContextExtensions
{
  private const string ClassItemKeyPrefix = "Platformus.Content.Class.";

  /// <summary>
  /// Gets the class (with the members and API methods) by slug.
  /// It's got once per request (e.g. both by the authorization handler and by the action), the next calls get the same
  /// one.
  /// </summary>
  /// <param name="httpContext">HTTP context the class is stored in.</param>
  /// <param name="classCache">Cache the class is got from.</param>
  /// <param name="slug">Slug of the class.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Class, or <c>null</c> if there is no class with the slug.</returns>
  public static async Task<Class?> GetClassAsync(this HttpContext httpContext, ClassCache classCache, string slug, CancellationToken cancellationToken = default)
  {
    string key = ClassItemKeyPrefix + slug;

    if (httpContext.Items.TryGetValue(key, out object? item))
      return item as Class;

    Class? @class = await classCache.GetAsync(new ClassFilter { Slug = new StringFilter { Equals = slug } }, cancellationToken);

    httpContext.Items[key] = @class;
    return @class;
  }

  /// <summary>
  /// Evaluates the policy the standard way, as the authorization middleware does: the user is authenticated by the
  /// schemes of the policy. The user of the request is kept, the caller decides whether to replace it with the returned
  /// one (e.g. so the action gets the user of the satisfied policy).
  /// </summary>
  /// <param name="httpContext">HTTP context of the request.</param>
  /// <param name="policy">Policy to evaluate.</param>
  /// <param name="resource">Resource the policy is evaluated for (e.g. a class).</param>
  /// <returns>User authenticated by the policy if it's satisfied, or <c>null</c>.</returns>
  public static async Task<ClaimsPrincipal?> EvaluatePolicyAsync(this HttpContext httpContext, AuthorizationPolicy policy, object? resource)
  {
    // The policy evaluator is resolved here, as it depends on the authorization handlers through the authorization
    // service, so the handlers that evaluate the policies can't get it injected.
    IPolicyEvaluator policyEvaluator = httpContext.RequestServices.GetRequiredService<IPolicyEvaluator>();
    ClaimsPrincipal user = httpContext.User;

    // The authentication replaces the user of the request with the one of the policy.
    try
    {
      AuthenticateResult authenticateResult = await policyEvaluator.AuthenticateAsync(policy, httpContext);
      ClaimsPrincipal policyUser = httpContext.User;

      return (await policyEvaluator.AuthorizeAsync(policy, authenticateResult, httpContext, resource)).Succeeded ? policyUser : null;
    }

    finally
    {
      httpContext.User = user;
    }
  }
}
