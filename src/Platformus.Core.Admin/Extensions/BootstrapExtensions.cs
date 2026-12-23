// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Bootstrap integration helpers.
/// </summary>
public static class BootstrapExtensions
{
  /// <summary>
  /// Replaces the Blazor validation CSS classes of an input ("modified", "valid", "invalid") with the Bootstrap ones.
  /// Only the invalid state is shown, the valid fields stay neutral.
  /// </summary>
  /// <param name="cssClass">CSS classes of the input.</param>
  /// <returns>CSS classes, or <c>null</c> if there are none.</returns>
  public static string? ToBootstrapValidationClasses(this string? cssClass)
  {
    if (string.IsNullOrWhiteSpace(cssClass))
      return null;

    return string.Join(
      ' ',
      cssClass.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(c => c != "modified" && c != "valid")
        .Select(c => c == "invalid" ? "is-invalid" : c)
    );
  }
}
