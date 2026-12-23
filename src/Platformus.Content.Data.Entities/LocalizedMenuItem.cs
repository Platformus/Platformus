// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Menu item localization for one culture.
/// </summary>
public class LocalizedMenuItem : IEntity<int, int>
{
  /// <summary>
  /// ID of the localized menu item.
  /// </summary>
  public int MenuItemId { get; set; }

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Menu item name in this culture.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Localized menu item.
  /// </summary>
  public virtual MenuItem? MenuItem { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
