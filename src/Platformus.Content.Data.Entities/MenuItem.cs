// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Menu item. It can contain nested items.
/// </summary>
public class MenuItem : IEntity<int>
{
  /// <summary>
  /// Menu item ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the menu.
  /// </summary>
  public int MenuId { get; set; }

  /// <summary>
  /// ID of the parent item, or <c>null</c> on the top level.
  /// </summary>
  public int? ParentId { get; set; }

  /// <summary>
  /// Ancestor IDs separated by slashes (e.g. "/1/5/", or "/" on the top level).
  /// Set on creation and used to find all the nested items.
  /// </summary>
  public string Path { get; set; } = null!;

  /// <summary>
  /// URL the item links to.
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Sort order among the siblings.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Menu the item belongs to.
  /// </summary>
  public virtual Menu? Menu { get; set; }

  /// <summary>
  /// Parent item, or <c>null</c> on the top level.
  /// </summary>
  public virtual MenuItem? Parent { get; set; }

  /// <summary>
  /// Localizations (the item name in each culture).
  /// </summary>
  public virtual ICollection<LocalizedMenuItem>? LocalizedMenuItems { get; set; }
}
