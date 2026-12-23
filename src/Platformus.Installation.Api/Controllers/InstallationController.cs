// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platformus.Installation.Api.Services.Abstractions;

namespace Platformus.Installation.Api.Controllers;

/// <summary>
/// Installation API. It's anonymous, as there are no users before the installation.
/// </summary>
[AllowAnonymous]
[Route("api/v1/installation")]
[ApiExplorerSettings]
public class InstallationController : ControllerBase
{
  private readonly IInstaller installer;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public InstallationController(IInstaller installer)
  {
    this.installer = installer;
  }

  /// <summary>
  /// Gets the installation state.
  /// </summary>
  /// <returns>Installation state.</returns>
  [HttpGet]
  public async Task<ActionResult<InstallationState>> GetAsync(CancellationToken cancellationToken = default)
  {
    return new InstallationState { IsInstalled = await this.installer.IsInstalledAsync(cancellationToken) };
  }

  /// <summary>
  /// Creates the administrator from the configuration if there are no users.
  /// Does nothing if the app is installed already.
  /// </summary>
  /// <returns>Installation state afterwards.</returns>
  [HttpPost]
  public async Task<ActionResult<InstallationState>> PostAsync(CancellationToken cancellationToken = default)
  {
    return new InstallationState { IsInstalled = await this.installer.InstallAsync(cancellationToken) };
  }
}
