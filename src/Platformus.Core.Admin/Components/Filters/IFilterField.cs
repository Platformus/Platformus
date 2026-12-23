// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Field of a <see cref="Filter"/>.
/// The field adds itself to the filter on initialization and keeps its value in the query parameters of the URL.
/// </summary>
public interface IFilterField
{
  /// <summary>
  /// Field label, also shown in the list of the active filters.
  /// </summary>
  string Label { get; }

  /// <summary>
  /// Field value as a text for the list of the active filters, or <c>null</c> if the field is empty.
  /// </summary>
  string? DisplayValue { get; }

  /// <summary>
  /// Returns the query parameters of the field.
  /// </summary>
  /// <returns>Values by parameter names. A null or empty value removes the parameter from the URL.</returns>
  IReadOnlyDictionary<string, string?> GetValues();

  /// <summary>
  /// Takes the values from the query parameters of the current URL (e.g. after the back button is clicked).
  /// </summary>
  void ReadValues();

  /// <summary>
  /// Clears the field without applying the filter.
  /// </summary>
  void Reset();
}
