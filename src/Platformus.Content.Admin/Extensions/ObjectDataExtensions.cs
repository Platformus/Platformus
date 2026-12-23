// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Microsoft.Extensions.Localization;
using Platformus.Content.Admin.ApiClients;
using Platformus.Content.Api.Dto;
using Platformus.Content.Shared;
using Platformus.Core.Admin.Extensions;
using Platformus.Core.Shared.Extensions;

namespace Platformus.Content.Admin.Extensions;

/// <summary>
/// Extensions of <see cref="ObjectData"/>.
/// </summary>
public static class ObjectDataExtensions
{
  /// <summary>
  /// Returns the object title: the value of the title member (see <see cref="ClassExtensions.GetTitleMember"/>), or
  /// "#ID" if it's empty.
  /// </summary>
  /// <param name="object">Object.</param>
  /// <param name="titleMember">Title member, or <c>null</c> if the class has none.</param>
  /// <returns>Title.</returns>
  public static string GetTitle(this ObjectData @object, Member? titleMember)
  {
    string? title = titleMember != null && @object.TryGetValue(titleMember.Code!.ToCamelCase(), out JsonElement value) && value.ValueKind == JsonValueKind.String
      ? value.GetString()
      : null;

    return string.IsNullOrWhiteSpace(title) ? $"#{@object.Id}" : title;
  }

  /// <summary>
  /// Returns the related object IDs of a relation member, whether the object has a single ID or a list.
  /// </summary>
  /// <param name="object">Object.</param>
  /// <param name="member">Relation member.</param>
  /// <returns>IDs, or an empty list if there are none.</returns>
  public static IEnumerable<int> GetRelatedObjectIds(this ObjectData @object, Member member)
  {
    if (!@object.TryGetValue(member.Code!.ToCamelCase(), out JsonElement value))
      return [];

    return value.ValueKind switch {
      JsonValueKind.Number => [value.GetInt32()],
      JsonValueKind.Array => value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.Number).Select(v => v.GetInt32()).ToList(),
      _ => []
    };
  }

  /// <summary>
  /// Formats the member value to display: dates in the current culture, flags as yes or no, files as their names,
  /// several values separated by commas.
  /// </summary>
  /// <param name="object">Object.</param>
  /// <param name="member">Member with the type.</param>
  /// <param name="coreLocalizer">Core localizer (for yes and no).</param>
  /// <returns>Text, or <c>null</c> if there is no value.</returns>
  public static string? Format(this ObjectData @object, Member member, IStringLocalizer coreLocalizer)
  {
    if (!@object.TryGetValue(member.Code!.ToCamelCase(), out JsonElement value))
      return null;

    if (value.ValueKind == JsonValueKind.Array)
    {
      List<string> values = value.EnumerateArray().Select(v => Format(v, member, coreLocalizer)).Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList();

      return values.Count == 0 ? null : string.Join(", ", values);
    }

    return Format(value, member, coreLocalizer);
  }

  private static string? Format(JsonElement value, Member member, IStringLocalizer coreLocalizer)
  {
    return value.ValueKind switch {
      JsonValueKind.Null or JsonValueKind.Undefined => null,
      JsonValueKind.True => coreLocalizer.YesNo(true),
      JsonValueKind.False => coreLocalizer.YesNo(false),
      // A date is a day of the calendar, a moment is in UTC, so it's shown in the local time.
      JsonValueKind.String when MemberTypes.IsDateTime(member.MemberTypeId) && value.TryGetDateTime(out DateTime dateTime) =>
        member.MemberTypeId == MemberTypes.Date ? dateTime.ToShortDateString() : dateTime.ToLocalTime().ToShortDateAndTimeString(),
      JsonValueKind.String => value.GetString(),
      JsonValueKind.Object when MemberTypes.IsFile(member.MemberTypeId) && value.TryGetProperty("name", out JsonElement name) => name.GetString(),
      _ => value.ToString()
    };
  }
}
