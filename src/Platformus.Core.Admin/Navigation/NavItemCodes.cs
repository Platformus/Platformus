// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Codes of the dropdowns of the menu shared by the modules and the applications (see <see cref="NavItem.Code"/>),
/// e.g. the order states of a shop are added to the Configuration dropdown.
/// </summary>
public static class NavItemCodes
{
  /// <summary>
  /// The users and the roles.
  /// </summary>
  public const string Access = "Access";

  /// <summary>
  /// The settings of the modules and the applications (e.g. the cultures and the classes).
  /// </summary>
  public const string Configuration = "Configuration";
}
