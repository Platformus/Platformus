// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with the moments (see <see cref="MemberValueKind.DateTime"/> and <see cref="DateTimeValues"/>): a date
/// and time with an offset or "Z" (e.g. "1969-07-20T22:17:40+02:00"), stored in UTC and returned with "Z". A time
/// without an offset is invalid, so the local time isn't taken for UTC.
/// </summary>
public class DateTimeMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.DateTime;

  /// <inheritdoc/>
  public override bool IsFilterable => true;

  /// <inheritdoc/>
  public override bool IsSortable => true;

  /// <inheritdoc/>
  public override bool TryRead(JsonElement json, out object? value)
  {
    value = json.ValueKind == JsonValueKind.String && this.TryParseValue(json.GetString()!, out DateTime dateTime) ? dateTime : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }

  /// <inheritdoc/>
  public override object? Write(object? value)
  {
    return value is DateTime dateTime ? DateTimeValues.AsUtc(dateTime) : value;
  }

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    return value is not DateTime && JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;
  }

  /// <summary>
  /// Parses a value (or a value of a filter): a moment by default.
  /// </summary>
  /// <param name="text">Text of the value.</param>
  /// <param name="value">Stored value.</param>
  /// <param name="isFilter">Whether it's a value of a filter (a moment without an offset is UTC then).</param>
  /// <returns><c>true</c> if the text is a value of the type.</returns>
  public virtual bool TryParseValue(string text, out DateTime value, bool isFilter = false)
  {
    return DateTimeValues.TryParseMoment(text, isOffsetRequired: !isFilter, out value);
  }
}
