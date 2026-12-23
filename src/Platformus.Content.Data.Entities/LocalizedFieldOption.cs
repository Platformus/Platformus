// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Field option localization for one culture.
/// </summary>
public class LocalizedFieldOption : IEntity<int, int>
{
  /// <summary>
  /// ID of the localized option.
  /// </summary>
  public int FieldOptionId { get; set; }

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Option value in this culture.
  /// </summary>
  public string Value { get; set; } = null!;

  /// <summary>
  /// Localized option.
  /// </summary>
  public virtual FieldOption? FieldOption { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
