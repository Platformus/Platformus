// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Domain.Models;
using Platformus.Content.Shared;

namespace Platformus.Content.Domain.Services.Extensions;

/// <summary>
/// Extensions of <see cref="Member"/>: access to its parameters.
/// </summary>
public static class MemberExtensions
{
  /// <summary>
  /// Returns the class ID of the related objects of a relation member.
  /// </summary>
  /// <param name="member">Relation member.</param>
  /// <returns>Class ID, or <c>null</c> if it isn't set.</returns>
  public static int? GetRelatedClassId(this Member member)
  {
    return JsonParameters.GetInteger(member.Parameters, MemberTypeParameters.Class);
  }

  /// <summary>
  /// Checks whether a member has several values (a list in the values of the objects), e.g. the multiple choices or
  /// images. Only some types allow it (see <see cref="MemberTypes.CanBeMultiple"/>).
  /// </summary>
  /// <param name="member">Member with the type.</param>
  /// <returns><c>true</c> if it has.</returns>
  public static bool IsMultiple(this Member member)
  {
    return MemberTypes.CanBeMultiple(member.MemberTypeId) && JsonParameters.GetBoolean(member.Parameters, MemberTypeParameters.IsMultiple);
  }
}
