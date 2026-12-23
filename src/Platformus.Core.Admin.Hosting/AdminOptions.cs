// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Hosting;

/// <summary>
/// Options of serving the admin panel by the app (see <c>app.UsePlatformusAdmin()</c>), the "Admin" configuration
/// section.
/// </summary>
public class AdminOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Admin";

  /// <summary>
  /// Path the admin panel is served at, "/admin" by default, so the site of the app can be at the root. It's "/" if the
  /// app is the admin panel only (e.g. of a mobile app).
  /// </summary>
  public string Path { get; set; } = "/admin";
}
