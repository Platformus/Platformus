// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Element of the navigation menu: an item (a link or a dropdown, see <see cref="NavItem"/>) or a separator (see
/// <see cref="NavSeparator"/>).
/// </summary>
public abstract class NavElement
{
  /// <summary>
  /// Sort order in the menu or in a dropdown. The positions are shared by all the modules,
  /// so the elements of different modules can be mixed.
  /// </summary>
  public int Position { get; set; }
}
