// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Content.Data.Entities;

/// <summary>
/// Form field type (e.g. text box).
/// </summary>
public class FieldType : IEntity<string>
{
  /// <summary>
  /// Field type ID (e.g. "textBox").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Localization key of the name (e.g. "FieldTypes.TextBox").
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Full name of the C# class of the validator of the values (see <c>IFieldValidator</c>), or <c>null</c> if there are
  /// only the standard checks.
  /// </summary>
  public string? ValidatorCSharpClassName { get; set; }

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Fields of this type.
  /// </summary>
  public virtual ICollection<Field>? Fields { get; set; }
}
