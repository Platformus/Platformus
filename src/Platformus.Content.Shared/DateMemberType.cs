// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with the dates (see <see cref="DateTimeValues"/>): the days of the calendar without the time and the
/// time zone (e.g. a birthday, "1969-07-20"), stored and returned as the midnight (e.g. "1969-07-20T00:00:00").
/// </summary>
public class DateMemberType : DateTimeMemberType
{
  /// <inheritdoc/>
  public override object? Write(object? value) => value;

  /// <inheritdoc/>
  public override bool TryParseValue(string text, out DateTime value, bool isFilter = false)
  {
    return DateTimeValues.TryParseDate(text, out value);
  }
}
