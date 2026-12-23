// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Positions of an item of a <see cref="SortableList{TItem}"/> before and after it's dragged.
/// </summary>
public class SortableListEventArgs
{
  /// <summary>
  /// Index before the dragging.
  /// </summary>
  public int OldIndex { get; }

  /// <summary>
  /// Index after the dragging.
  /// </summary>
  public int NewIndex { get; }

  /// <summary>
  /// Creates the arguments.
  /// </summary>
  /// <param name="oldIndex">Index before the dragging.</param>
  /// <param name="newIndex">Index after the dragging.</param>
  public SortableListEventArgs(int oldIndex, int newIndex)
  {
    this.OldIndex = oldIndex;
    this.NewIndex = newIndex;
  }
}
