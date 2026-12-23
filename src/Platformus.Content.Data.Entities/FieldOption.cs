// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Option to choose from in a radio button or drop-down list field.
/// </summary>
public class FieldOption : IEntity<int>
{
  /// <summary>
  /// Option ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the field.
  /// </summary>
  public int FieldId { get; set; }

  /// <summary>
  /// Sort order within the field.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Field the option belongs to.
  /// </summary>
  public virtual Field? Field { get; set; }

  /// <summary>
  /// Localizations (the option value in each culture).
  /// </summary>
  public virtual ICollection<LocalizedFieldOption>? LocalizedFieldOptions { get; set; }
}
