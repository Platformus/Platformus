// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Installation.Api.Controllers;

/// <summary>
/// Installation state (see <see cref="InstallationController"/>).
/// </summary>
public class InstallationState
{
  /// <summary>
  /// Whether the app is installed (there is at least one user).
  /// </summary>
  public bool IsInstalled { get; set; }
}
