// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Item of the navigation menu: a link, or a dropdown with the nested elements.
/// </summary>
public class NavItem : NavElement
{
  /// <summary>
  /// Page URL, or <c>null</c> for a dropdown.
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Code of a dropdown (e.g. "Configuration", see <see cref="NavItemCodes"/>): the dropdowns with the same code are
  /// merged into one, so the modules and the applications can add their items to the same dropdown.
  /// The items without the codes aren't merged.
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Bootstrap Icons icon name without the "bi-" prefix (e.g. "people"), shown before the label.
  /// </summary>
  public string? Icon { get; set; }

  /// <summary>
  /// Item text.
  /// </summary>
  public string? Label { get; set; }

  /// <summary>
  /// Policy the item is shown with (e.g. <c>Permissions.AccessView</c>, see
  /// <see cref="Extensions.AuthorizationOptionsExtensions.AddPermissionPolicies"/>).
  /// An item without it is shown to anyone, a dropdown is shown if any of its items is shown.
  /// </summary>
  public string? Policy { get; set; }

  /// <summary>
  /// Nested elements of a dropdown (the items and the separators).
  /// </summary>
  public IEnumerable<NavElement>? Items { get; set; }
}
