// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Forms;

/// <summary>
/// Field of a form of the site, the model of the field views (see <see cref="FormViewComponent"/>).
/// </summary>
public class FieldViewModel
{
  /// <summary>
  /// Name in the current culture.
  /// </summary>
  public string Name { get; init; } = string.Empty;

  /// <summary>
  /// Field code, the name of its value.
  /// </summary>
  public string Code { get; init; } = string.Empty;

  /// <summary>
  /// ID of the field type (e.g. "textBox"), its view is named by it ("_TextBox").
  /// </summary>
  public string FieldTypeId { get; init; } = string.Empty;

  /// <summary>
  /// Whether the field must be filled in.
  /// </summary>
  public bool IsRequired { get; init; }

  /// <summary>
  /// Options in the current culture (radio button and drop-down lists only).
  /// </summary>
  public IReadOnlyList<string> Options { get; init; } = [];

  /// <summary>
  /// Extensions of the files the field accepts (file uploads only), e.g. for the "accept" attribute of the input.
  /// </summary>
  public IReadOnlyList<string> FileExtensions { get; init; } = [];

  /// <summary>
  /// Submitted value, if the submission is returned with the errors (so the visitor doesn't enter it again).
  /// </summary>
  public string? Value { get; init; }

  /// <summary>
  /// Error of the submitted value, or <c>null</c>.
  /// </summary>
  public string? Error { get; init; }
}
