// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Item of <see cref="SortableTree{TItem}"/> passed to its template.
/// </summary>
/// <param name="Item">Item itself.</param>
/// <param name="Depth">Nesting level of the item, starting from 1.</param>
public record SortableTreeItem<TItem>(TItem Item, int Depth);
