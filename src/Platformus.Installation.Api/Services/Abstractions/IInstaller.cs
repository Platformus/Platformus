// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Installation.Api.Services.Abstractions;

/// <summary>
/// Installs the app by creating the first administrator.
/// </summary>
public interface IInstaller
{
  /// <summary>
  /// Checks whether the app is installed.
  /// </summary>
  /// <returns><c>true</c> if there is at least one user.</returns>
  Task<bool> IsInstalledAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Creates the administrator from the configuration if there are no users.
  /// </summary>
  /// <returns><c>true</c> if the app is installed afterwards, <c>false</c> if the configuration has no administrator credentials.</returns>
  Task<bool> InstallAsync(CancellationToken cancellationToken = default);
}
