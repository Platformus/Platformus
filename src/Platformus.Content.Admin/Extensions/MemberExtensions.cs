// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto;
using Platformus.Content.Shared;

namespace Platformus.Content.Admin.Extensions;

/// <summary>
/// Access to the member parameters.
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
  /// Checks whether a member has several values (e.g. related objects or images). Only some types allow it
  /// (see <see cref="MemberTypes.CanBeMultiple"/>).
  /// </summary>
  /// <param name="member">Member with the type.</param>
  /// <returns><c>true</c> if it has.</returns>
  public static bool IsMultiple(this Member member)
  {
    return MemberTypes.CanBeMultiple(member.MemberTypeId) && JsonParameters.GetBoolean(member.Parameters, MemberTypeParameters.IsMultiple);
  }

  /// <summary>
  /// Returns the options of a choice member in their order.
  /// </summary>
  /// <param name="member">Choice member.</param>
  /// <returns>Options, or an empty list if there are none.</returns>
  public static string[] GetOptions(this Member member)
  {
    return MemberTypeParameters.ParseOptions(JsonParameters.GetString(member.Parameters, MemberTypeParameters.Options));
  }

  /// <summary>
  /// Returns the allowed extensions of the files of a file member (e.g. "pdf").
  /// </summary>
  /// <param name="member">File member.</param>
  /// <returns>Extensions, or an empty list if any file is allowed.</returns>
  public static string[] GetExtensions(this Member member)
  {
    return MemberTypeParameters.ParseExtensions(JsonParameters.GetString(member.Parameters, MemberTypeParameters.Extensions));
  }

  /// <summary>
  /// Checks whether the member must have a value (or a related object).
  /// </summary>
  /// <param name="member">Member.</param>
  /// <returns><c>true</c> if it must.</returns>
  public static bool IsRequired(this Member member)
  {
    return JsonParameters.GetBoolean(member.Parameters, MemberTypeParameters.IsRequired);
  }
}
