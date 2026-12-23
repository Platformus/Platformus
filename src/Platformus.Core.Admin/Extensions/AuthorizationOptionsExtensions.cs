// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Registration of the admin panel policies.
/// </summary>
public static class AuthorizationOptionsExtensions
{
  /// <summary>
  /// Adds the policies of the view and manage permissions of a section, named as the permissions (e.g.
  /// <c>[Authorize(Policy = Permissions.AccessView)]</c>). The view policy is satisfied by any of the permissions, as
  /// the ones who manage the items can view them too, the manage policy is satisfied only by the manage permission.
  /// </summary>
  /// <param name="options">Authorization options.</param>
  /// <param name="viewPermissionCode">Code of the view permission (e.g. "Access.View").</param>
  /// <param name="managePermissionCode">Code of the manage permission (e.g. "Access.Manage").</param>
  public static void AddPermissionPolicies(this AuthorizationOptions options, string viewPermissionCode, string managePermissionCode)
  {
    options.AddPolicy(viewPermissionCode, p => p.RequireClaim(Shared.ClaimTypes.Permission, viewPermissionCode, managePermissionCode));
    options.AddPolicy(managePermissionCode, p => p.RequireClaim(Shared.ClaimTypes.Permission, managePermissionCode));
  }
}
