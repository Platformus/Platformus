// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Property value localization for one culture (localizable members only).
/// </summary>
public class LocalizedProperty : IEntity<int, int>
{
  /// <summary>
  /// ID of the localized property.
  /// </summary>
  public int PropertyId { get; set; }

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Property value in this culture.
  /// </summary>
  public string? StringValue { get; set; }

  /// <summary>
  /// Localized property.
  /// </summary>
  public virtual Property? Property { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
