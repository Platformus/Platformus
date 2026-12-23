// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Editors of the member values in the admin panel (see <see cref="MemberType.EditorId"/>).
/// </summary>
public class MemberValueEditors
{
  /// <summary>
  /// Checkbox for a flag.
  /// </summary>
  public const string Checkbox = "checkbox";

  /// <summary>
  /// Box for a number.
  /// </summary>
  public const string Number = "number";

  /// <summary>
  /// Box for a single-line text (e.g. a title or a URL).
  /// </summary>
  public const string TextBox = "textBox";

  /// <summary>
  /// Box for a multiline text.
  /// </summary>
  public const string TextArea = "textArea";

  /// <summary>
  /// HTML editor (TinyMCE).
  /// </summary>
  public const string Html = "html";

  /// <summary>
  /// List of the options of a choice member, or their checkboxes if it has several values.
  /// </summary>
  public const string Choice = "choice";

  /// <summary>
  /// Box for a date.
  /// </summary>
  public const string Date = "date";

  /// <summary>
  /// Box for a date and time.
  /// </summary>
  public const string DateTime = "dateTime";

  /// <summary>
  /// Box for a file of the file manager, or a list of them if the member has several values.
  /// </summary>
  public const string File = "file";

  /// <summary>
  /// Box for an image with its preview, or a list of them if the member has several values.
  /// </summary>
  public const string Image = "image";

  /// <summary>
  /// Selector of the related objects.
  /// </summary>
  public const string Relation = "relation";
}
