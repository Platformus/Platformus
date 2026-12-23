// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Lets the navigation menu know that the items of a module changed (e.g. a class was added), so it reloads them.
/// </summary>
public class NavNotifier
{
  /// <summary>
  /// Raised when the items change.
  /// </summary>
  public event Func<Task>? Changed;

  /// <summary>
  /// Raises <see cref="Changed"/> and waits for the handlers.
  /// </summary>
  public async Task NotifyChangedAsync()
  {
    // Invoking the event itself would return the task of the last handler only.
    foreach (Func<Task> handler in this.Changed?.GetInvocationList().Cast<Func<Task>>() ?? [])
      await handler();
  }
}
