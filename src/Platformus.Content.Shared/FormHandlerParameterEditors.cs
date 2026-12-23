// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Editors of the form handler parameters (see <see cref="FormHandlerParameter"/>), they set the type of the value.
/// </summary>
public class FormHandlerParameterEditors
{
  /// <summary>
  /// Text box, the value is a string.
  /// </summary>
  public const string TextBox = "textBox";

  /// <summary>
  /// Checkbox, the value is a boolean.
  /// </summary>
  public const string Checkbox = "checkbox";

  /// <summary>
  /// Drop-down list of the classes, the value is the ID of the class.
  /// </summary>
  public const string ClassSelect = "classSelect";
}
