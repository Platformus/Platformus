// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type with HTML values. They are stored as the plain text ones, but they can't be the object titles, and the
/// objects can't be filtered or sorted by them.
/// </summary>
public class HtmlMemberType : TextMemberType
{
  /// <inheritdoc/>
  public override bool CanBeTitle => false;

  /// <inheritdoc/>
  public override bool IsFilterable => false;

  /// <inheritdoc/>
  public override bool IsSortable => false;
}
