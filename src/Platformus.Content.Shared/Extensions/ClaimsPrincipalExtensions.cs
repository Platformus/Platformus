// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;

namespace Platformus.Content.Shared.Extensions;

/// <summary>
/// Checks the content permissions of the user (see <see cref="Permissions"/>): to all the content, or to the objects of
/// a class (they are created with the classes, so they have no policies). The API and the admin panel check them the
/// same way.
/// </summary>
public static class ClaimsPrincipalExtensions
{
  /// <summary>
  /// Checks whether the user can view the objects of the class: with any content permission or permission of the class.
  /// </summary>
  /// <param name="user">User.</param>
  /// <param name="classCode">Class code (e.g. "Review"), or <c>null</c> to check only the content permissions.</param>
  public static bool CanViewObjects(this ClaimsPrincipal user, string? classCode)
  {
    return user.HasPermission(Permissions.ContentView) || user.CanManageObjects(classCode) ||
      (classCode != null && user.HasPermission(Permissions.ContentViewOf(classCode)));
  }

  /// <summary>
  /// Checks whether the user can manage the objects of the class (including the drafts): with the manage content
  /// permission or the one of the class.
  /// </summary>
  /// <param name="user">User.</param>
  /// <param name="classCode">Class code (e.g. "Review"), or <c>null</c> to check only the content permission.</param>
  public static bool CanManageObjects(this ClaimsPrincipal user, string? classCode)
  {
    return user.HasPermission(Permissions.ContentManage) || (classCode != null && user.HasPermission(Permissions.ContentManageOf(classCode)));
  }

  /// <summary>
  /// Checks whether the user has any content permission, to all the content or to the objects of a class (e.g. to get
  /// the classes an object form needs).
  /// </summary>
  /// <param name="user">User.</param>
  public static bool HasContentPermission(this ClaimsPrincipal user)
  {
    return user.FindAll(Core.Shared.ClaimTypes.Permission).Any(c => c.Value.StartsWith(Permissions.ContentPrefix, StringComparison.Ordinal));
  }

  private static bool HasPermission(this ClaimsPrincipal user, string code)
  {
    return user.HasClaim(Core.Shared.ClaimTypes.Permission, code);
  }
}
