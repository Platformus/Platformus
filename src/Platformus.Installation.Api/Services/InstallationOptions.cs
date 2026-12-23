// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Installation.Api.Services;

/// <summary>
/// First administrator, created when there are no users yet.
/// The "Installation" configuration section.
/// Remove the password from the configuration after the first login.
/// </summary>
public class InstallationOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "Installation";

  /// <summary>
  /// First administrator to create.
  /// </summary>
  public AdministratorOptions Administrator { get; set; } = new();
}
