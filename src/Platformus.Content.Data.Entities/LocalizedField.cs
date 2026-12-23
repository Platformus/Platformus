// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Field localization for one culture.
/// </summary>
public class LocalizedField : IEntity<int, int>
{
  /// <summary>
  /// ID of the localized field.
  /// </summary>
  public int FieldId { get; set; }

  /// <summary>
  /// ID of the culture (e.g. "en").
  /// </summary>
  public string CultureId { get; set; } = null!;

  /// <summary>
  /// Field name in this culture.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Localized field.
  /// </summary>
  public virtual Field? Field { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public virtual Culture? Culture { get; set; }
}
