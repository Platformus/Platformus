// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Menu (e.g. main menu).
/// </summary>
public class Menu : IEntity<int>
{
  /// <summary>
  /// Menu ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Unique code (e.g. "Main").
  /// </summary>
  public string Code { get; set; } = null!;

  /// <summary>
  /// Maximum nesting level of the items (1 allows top-level items only).
  /// </summary>
  public int MaxDepth { get; set; }

  /// <summary>
  /// Items of all levels.
  /// </summary>
  public virtual ICollection<MenuItem>? MenuItems { get; set; }
}
