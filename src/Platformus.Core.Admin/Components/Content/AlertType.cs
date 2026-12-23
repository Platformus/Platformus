// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Type of an alert that sets its color (e.g. <c>Warning</c> is the alert-warning class).
/// </summary>
public enum AlertType
{
  /// <summary>
  /// Neutral information.
  /// </summary>
  Info,

  /// <summary>
  /// Successful action.
  /// </summary>
  Success,

  /// <summary>
  /// Warning.
  /// </summary>
  Warning,

  /// <summary>
  /// Error.
  /// </summary>
  Danger
}
