// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Shows the toasts (short messages in the page corner, e.g. about the API errors).
/// </summary>
public class ToastService
{
  /// <summary>
  /// Raised when a toast must be shown. The Toasts component of the layout shows it.
  /// </summary>
  public event Action<ToastMessage>? Notified;

  /// <summary>
  /// Shows a toast.
  /// </summary>
  /// <param name="message">Toast to show.</param>
  public void Notify(ToastMessage message)
  {
    this.Notified?.Invoke(message);
  }
}
