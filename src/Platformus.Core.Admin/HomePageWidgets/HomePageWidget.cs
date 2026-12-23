// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.HomePageWidgets;

/// <summary>
/// Widget of the home page (see <see cref="PlatformusAdminModule.HomePageWidgets"/>).
/// </summary>
public class HomePageWidget
{
  /// <summary>
  /// Type of the component to render (e.g. one derived from <see cref="HomePageWidgetBase"/>).
  /// </summary>
  public required Type Type { get; set; }

  /// <summary>
  /// Sort order on the page. The positions are shared by all the modules, so the widgets of different modules can be
  /// mixed.
  /// </summary>
  public int Position { get; set; }
}
