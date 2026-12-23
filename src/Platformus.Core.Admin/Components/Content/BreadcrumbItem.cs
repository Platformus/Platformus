// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Components;

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Item of a <see cref="Breadcrumb"/>.
/// </summary>
public class BreadcrumbItem
{
  /// <summary>
  /// Page URL, or <c>null</c> for an item that isn't a link (e.g. the current page).
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Action the item runs instead of opening a URL (e.g. opens a folder in a side panel). It's created for the
  /// component that handles it, so that component is rendered after (e.g.
  /// <c>EventCallback.Factory.Create(this, () => this.OpenFolderAsync(id))</c>).
  /// </summary>
  public EventCallback OnClick { get; set; }

  /// <summary>
  /// Item text.
  /// </summary>
  public string? Text { get; set; }
}
