// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto;

namespace Platformus.Content.Admin.Pages.Forms;

/// <summary>
/// Node of the form tree: a field (if <see cref="FieldOption"/> is <c>null</c>) or an option of the field.
/// </summary>
/// <param name="Field">Field, or the field of the option.</param>
/// <param name="FieldOption">Option, or <c>null</c> for a field node.</param>
public record FormTreeItem(Field Field, FieldOption? FieldOption = null)
{
  /// <summary>
  /// Node key: the option or the field itself.
  /// </summary>
  public object Key => (object?)this.FieldOption ?? this.Field;

  /// <summary>
  /// Parent node key: the field for an option, <c>null</c> for a field.
  /// </summary>
  public object? ParentKey => this.FieldOption == null ? null : this.Field;

  /// <summary>
  /// Sort order among the siblings.
  /// </summary>
  public int Position => (this.FieldOption != null ? this.FieldOption.Position : this.Field.Position) ?? 0;
}
