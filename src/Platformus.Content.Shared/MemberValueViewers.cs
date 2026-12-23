// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Viewers of the member values on the object pages of the admin panel (see
/// <see cref="MemberType.ViewerId"/>).
/// </summary>
public class MemberValueViewers
{
  /// <summary>
  /// Value as a text (e.g. a title, a number, or a date).
  /// </summary>
  public const string Text = "text";

  /// <summary>
  /// HTML rendered as is.
  /// </summary>
  public const string Html = "html";

  /// <summary>
  /// Links to the files.
  /// </summary>
  public const string File = "file";

  /// <summary>
  /// Images with their details.
  /// </summary>
  public const string Image = "image";

  /// <summary>
  /// Links to the related objects by their titles.
  /// </summary>
  public const string Relation = "relation";
}
