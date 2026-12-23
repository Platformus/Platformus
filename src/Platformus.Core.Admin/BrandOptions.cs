// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Brand the admin panel shows in the navbar: the logo and the name (e.g. of the app or of the client's company instead
/// of Platformus), the "Brand" configuration section (e.g. in "wwwroot/appsettings.json" of the admin panel) or
/// <c>services.Configure&lt;BrandOptions&gt;(o =&gt; o.Name = "Space Travel")</c>.
/// </summary>
public class BrandOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Brand";

  /// <summary>
  /// Name shown next to the logo, "Platformus" by default.
  /// </summary>
  public string Name { get; set; } = "Platformus";

  /// <summary>
  /// Address of the logo image (e.g. "/images/logo.svg"), the Platformus one by default. It's shown 32 pixels high.
  /// </summary>
  public string LogoUrl { get; set; } = "_content/Platformus.Core.Admin/platformus.svg";
}
