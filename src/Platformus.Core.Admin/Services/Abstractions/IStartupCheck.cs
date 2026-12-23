// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services.Abstractions;

/// <summary>
/// Check that runs before the admin panel is shown (e.g. whether the app is installed).
/// </summary>
public interface IStartupCheck
{
  /// <summary>
  /// Runs the check.
  /// </summary>
  /// <returns>
  /// Type of the component to show instead of the admin panel, or <c>null</c> if the check passed. The component gets
  /// the <c>OnCompleted</c> event callback to call when the check might pass.
  /// </returns>
  Task<Type?> CheckAsync();
}
