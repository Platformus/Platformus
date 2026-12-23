// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services.Abstractions;

/// <summary>
/// Keeps the settings of the user in the browser (e.g. the view of the file manager).
/// </summary>
public interface ILocalStorageService
{
  /// <summary>
  /// Gets a value.
  /// </summary>
  /// <param name="key">Key.</param>
  /// <returns>Value, or <c>null</c> if there is no such value (or the storage isn't available).</returns>
  Task<string?> GetAsync(string key);

  /// <summary>
  /// Sets a value.
  /// </summary>
  /// <param name="key">Key.</param>
  /// <param name="value">Value.</param>
  Task SetAsync(string key, string value);
}
