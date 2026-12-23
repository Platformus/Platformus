// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Requirement satisfied if the user can view (or manage) the objects of the class (of the objects API): has a content
/// permission or a permission of the class (see <see cref="ClassPermissionAuthorizationHandler"/>).
/// </summary>
public class ClassPermissionRequirement : IAuthorizationRequirement
{
  /// <summary>
  /// Whether the objects are managed (created, changed, or deleted) rather than viewed.
  /// </summary>
  public bool IsManage { get; }

  /// <summary>
  /// Creates the requirement.
  /// </summary>
  /// <param name="isManage">Whether the objects are managed rather than viewed.</param>
  public ClassPermissionRequirement(bool isManage)
  {
    this.IsManage = isManage;
  }
}
