// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Editors of the member parameters in the admin panel.
/// </summary>
public class MemberTypeParameterEditors
{
  /// <summary>
  /// Checkbox for a Boolean value.
  /// </summary>
  public const string Checkbox = "checkbox";

  /// <summary>
  /// Box for an integer.
  /// </summary>
  public const string IntegerBox = "integerBox";

  /// <summary>
  /// Box for a decimal number.
  /// </summary>
  public const string DecimalBox = "decimalBox";

  /// <summary>
  /// Box for a text.
  /// </summary>
  public const string TextBox = "textBox";

  /// <summary>
  /// Box for a multiline text (e.g. the options, one per line).
  /// </summary>
  public const string TextArea = "textArea";

  /// <summary>
  /// Switch between a single value and several ones for a Boolean value (<c>true</c> for several ones).
  /// </summary>
  public const string SingleOrMultiple = "singleOrMultiple";

  /// <summary>
  /// Class selector. The class ID is stored.
  /// </summary>
  public const string ClassSelect = "classSelect";

  /// <summary>
  /// Folder selector of the file manager (a folder can be created there too). The folder ID is stored.
  /// </summary>
  public const string FolderSelect = "folderSelect";
}
