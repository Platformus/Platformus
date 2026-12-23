// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Previewers of the member values in the object lists of the admin panel (see
/// <see cref="MemberType.PreviewerId"/>).
/// </summary>
public class MemberValuePreviewers
{
  /// <summary>
  /// Value as a text (e.g. a title, a number, or a date).
  /// </summary>
  public const string Text = "text";

  /// <summary>
  /// Titles of the related objects.
  /// </summary>
  public const string Relation = "relation";
}
