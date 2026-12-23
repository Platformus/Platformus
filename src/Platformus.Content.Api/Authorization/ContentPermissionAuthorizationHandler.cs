// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Platformus.Content.Shared.Extensions;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Satisfies <see cref="ContentPermissionRequirement"/> if the user has any content permission, to all the content or
/// to the objects of a class (see <see cref="ClaimsPrincipalExtensions.HasContentPermission"/>).
/// </summary>
public class ContentPermissionAuthorizationHandler : AuthorizationHandler<ContentPermissionRequirement>
{
  /// <inheritdoc/>
  protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ContentPermissionRequirement requirement)
  {
    if (context.User.HasContentPermission())
      context.Succeed(requirement);

    return Task.CompletedTask;
  }
}
