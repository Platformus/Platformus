// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Platformus.Content.Shared;

/// <summary>
/// Parses the dates of the values and the filters (ISO 8601, e.g. "1969-07-20" or "1969-07-20T20:17:40Z"), so they
/// have the same meaning everywhere. There are two kinds of them, stored in the same column without a time zone:
/// the dates (<see cref="MemberTypes.Date"/>, e.g. a birthday) are the days of the calendar, stored as the midnight,
/// and the moments (<see cref="MemberTypes.DateTime"/>, the creation and the last change, e.g. a meeting) are stored
/// in UTC and returned with "Z".
/// </summary>
public static class DateTimeValues
{
  /// <summary>
  /// Parses a date: the day without the time (e.g. "1969-07-20"), or with the midnight without an offset, as the dates
  /// are returned (e.g. "1969-07-20T00:00:00").
  /// </summary>
  /// <param name="value">Text of the date.</param>
  /// <param name="result">Midnight of the day, without a time zone.</param>
  /// <returns><c>true</c> if it's a date.</returns>
  public static bool TryParseDate(string? value, out DateTime result)
  {
    if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
    {
      result = date.ToDateTime(TimeOnly.MinValue);
      return true;
    }

    if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result) && result.Kind == DateTimeKind.Unspecified && result.TimeOfDay == TimeSpan.Zero)
      return true;

    result = default;
    return false;
  }

  /// <summary>
  /// Parses a moment: the date and time with an offset or "Z" (e.g. "1969-07-20T22:17:40+02:00"), converted to UTC.
  /// </summary>
  /// <param name="value">Text of the moment.</param>
  /// <param name="isOffsetRequired">
  /// Whether the offset is required (for the values, so the local time isn't taken for UTC). Otherwise the time
  /// without it is UTC (for the filters, e.g. "created.from=2026-01-01").
  /// </param>
  /// <param name="result">UTC time, without a time zone (as it's stored).</param>
  /// <returns><c>true</c> if it's a moment.</returns>
  public static bool TryParseMoment(string? value, bool isOffsetRequired, out DateTime result)
  {
    if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result))
      return false;

    if (result.Kind == DateTimeKind.Unspecified)
      return !isOffsetRequired;

    if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset moment))
      return false;

    result = DateTime.SpecifyKind(moment.UtcDateTime, DateTimeKind.Unspecified);
    return true;
  }

  /// <summary>
  /// Returns a stored moment (UTC without a time zone) as UTC, so it's returned with "Z".
  /// </summary>
  /// <param name="value">Stored moment.</param>
  /// <returns>UTC time.</returns>
  public static DateTime AsUtc(DateTime value)
  {
    return DateTime.SpecifyKind(value, DateTimeKind.Utc);
  }
}
