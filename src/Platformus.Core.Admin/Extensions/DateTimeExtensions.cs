// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of the dates and times.
/// </summary>
public static class DateTimeExtensions
{
  /// <summary>
  /// Formats the date and time to show it, the same way everywhere: the short date and time of the current culture,
  /// without the seconds (e.g. "10/26/2026 9:40 PM").
  /// </summary>
  /// <param name="dateTime">
  /// Date and time. A UTC one (e.g. the creation time) is converted to the local time, the one without a time zone
  /// (e.g. the value of a member) is shown as it is.
  /// </param>
  /// <returns>Formatted date and time.</returns>
  public static string ToShortDateAndTimeString(this DateTime dateTime)
  {
    return (dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime() : dateTime).ToString("g", CultureInfo.CurrentCulture);
  }
}
