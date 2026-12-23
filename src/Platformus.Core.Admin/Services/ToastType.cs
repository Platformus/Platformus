// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Toast type that sets its color.
/// </summary>
public enum ToastType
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
