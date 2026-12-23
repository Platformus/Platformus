// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Paths of the admin panel. It can be served in a folder (e.g. "/admin/", the base address of the page), so its paths
/// (e.g. "/forms") are combined with it ("/admin/forms"). The components that take the addresses (e.g. the buttons and
/// the breadcrumbs) combine them themselves.
/// </summary>
public static class NavigationManagerExtensions
{
  /// <summary>
  /// Combines the path of the admin panel with its base address (e.g. "/forms" becomes "/admin/forms"). The other
  /// addresses (e.g. "https://...", or the ones that are already combined) are kept.
  /// </summary>
  /// <param name="navigationManager">Navigation manager.</param>
  /// <param name="url">Path of the admin panel (e.g. "/forms" or "/users/1?tab=roles").</param>
  /// <returns>Address of the page, or <c>null</c> if the path isn't set.</returns>
  [return: NotNullIfNotNull(nameof(url))]
  public static string? ToAdminUrl(this NavigationManager navigationManager, string? url)
  {
    if (url == null || !url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
      return url;

    string basePath = new Uri(navigationManager.BaseUri).AbsolutePath;

    return basePath == "/" || url.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) ? url : basePath + url[1..];
  }

  /// <summary>
  /// Navigates to the page of the admin panel by its path (e.g. "/forms"), see <see cref="ToAdminUrl"/>.
  /// </summary>
  /// <param name="navigationManager">Navigation manager.</param>
  /// <param name="url">Path of the admin panel (e.g. "/forms").</param>
  /// <param name="forceLoad">Whether to load the page from the server.</param>
  /// <param name="replace">Whether to replace the current entry of the history.</param>
  public static void NavigateToAdmin(this NavigationManager navigationManager, string url, bool forceLoad = false, bool replace = false)
  {
    navigationManager.NavigateTo(navigationManager.ToAdminUrl(url), forceLoad, replace);
  }
}
