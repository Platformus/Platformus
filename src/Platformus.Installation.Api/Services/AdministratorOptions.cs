// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Installation.Api.Services;

/// <summary>
/// First administrator parameters (see <see cref="InstallationOptions"/>).
/// </summary>
public class AdministratorOptions
{
  /// <summary>
  /// Administrator name, "Administrator" by default.
  /// </summary>
  public string Name { get; set; } = "Administrator";

  /// <summary>
  /// Administrator email, used to log in.
  /// </summary>
  public string? Email { get; set; }

  /// <summary>
  /// Administrator password. Remove it from the configuration after the first login.
  /// </summary>
  public string? Password { get; set; }
}
