// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Api.Extensions;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Shared.Extensions;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Satisfies <see cref="ClassPermissionRequirement"/> if the user has a content permission or a permission of the class
/// (of the objects API, see <see cref="ClaimsPrincipalExtensions"/>). The class is taken from the resource (e.g. to
/// check the access to the included related objects) or from the "slug" route value. If there is no such class, the
/// content permissions are enough, so the API tells it's not found.
/// </summary>
public class ClassPermissionAuthorizationHandler : AuthorizationHandler<ClassPermissionRequirement>
{
  private readonly IHttpContextAccessor httpContextAccessor;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ClassPermissionAuthorizationHandler(IHttpContextAccessor httpContextAccessor)
  {
    this.httpContextAccessor = httpContextAccessor;
  }

  /// <inheritdoc/>
  protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ClassPermissionRequirement requirement)
  {
    // The resource is the HTTP context when the endpoints are authorized by the authorization middleware.
    HttpContext? httpContext = context.Resource as HttpContext ?? this.httpContextAccessor.HttpContext;
    Class? @class = context.Resource as Class;

    // The cache is scoped, so it is resolved from the request services.
    if (@class == null && httpContext?.GetRouteValue("slug") is string slug)
      @class = await httpContext.GetClassAsync(httpContext.RequestServices.GetRequiredService<ClassCache>(), slug, httpContext.RequestAborted);

    if (requirement.IsManage ? context.User.CanManageObjects(@class?.Code) : context.User.CanViewObjects(@class?.Code))
      context.Succeed(requirement);
  }
}
