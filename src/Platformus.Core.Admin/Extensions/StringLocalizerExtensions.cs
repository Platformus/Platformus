// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Localization;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of the string localizers.
/// </summary>
public static class StringLocalizerExtensions
{
  /// <summary>
  /// Returns the localized "Yes" or "No".
  /// </summary>
  /// <param name="localizer">Localizer with the "Yes" and "No" keys (e.g. the core one).</param>
  /// <param name="value">Value to localize.</param>
  /// <returns>Localized text.</returns>
  public static string YesNo(this IStringLocalizer localizer, bool value)
  {
    return localizer[value ? "Yes" : "No"];
  }
}
