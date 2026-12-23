// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto;
using Platformus.Content.Shared;

namespace Platformus.Content.Admin.Extensions;

/// <summary>
/// Extensions of <see cref="Class"/>.
/// </summary>
public static class ClassExtensions
{
  /// <summary>
  /// Returns the member whose values are the object titles: the one marked as the title, or else the first text one.
  /// </summary>
  /// <param name="class">Class with the members included.</param>
  /// <returns>Title member, or <c>null</c> if the class has no text members.</returns>
  public static Member? GetTitleMember(this Class @class)
  {
    return @class.Members?.FirstOrDefault(m => m.IsTitle && MemberTypes.CanBeTitle(m.MemberTypeId))
      ?? @class.Members?.OrderBy(m => m.Position).FirstOrDefault(m => MemberTypes.CanBeTitle(m.MemberTypeId));
  }
}
