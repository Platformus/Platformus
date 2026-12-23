// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Fills a field of a form from another one (e.g. the code from the name) until the field is changed manually. A field
/// with a value (e.g. of an edited object) is never filled, so the identifiers aren't changed by renaming.
/// </summary>
public class AutoFill
{
  private string? filledValue;

  /// <summary>
  /// Returns the new value of the field.
  /// </summary>
  /// <param name="value">Current value of the field.</param>
  /// <param name="generatedValue">Value made from the other field (e.g. by <c>ToCode</c>).</param>
  /// <returns>The generated value if the field is empty or was filled before, otherwise its own value.</returns>
  public string? Fill(string? value, string? generatedValue)
  {
    if (!string.IsNullOrEmpty(value) && value != this.filledValue)
      return value;

    this.filledValue = string.IsNullOrEmpty(generatedValue) ? null : generatedValue;
    return this.filledValue;
  }
}
