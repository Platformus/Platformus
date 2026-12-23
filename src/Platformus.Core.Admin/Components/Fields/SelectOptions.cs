// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Options of a <see cref="Select{TValue}"/>, added by its <see cref="SelectOption"/> components (it renders them).
/// </summary>
public sealed class SelectOptions
{
  private readonly List<SelectOption> options = [];
  private readonly Action changed;

  internal IReadOnlyList<SelectOption> All => this.options;

  internal SelectOptions(Action changed)
  {
    this.changed = changed;
  }

  internal void Add(SelectOption option)
  {
    this.options.Add(option);
    this.changed();
  }

  internal void Remove(SelectOption option)
  {
    if (this.options.Remove(option))
      this.changed();
  }

  internal void Refresh()
  {
    this.changed();
  }
}
