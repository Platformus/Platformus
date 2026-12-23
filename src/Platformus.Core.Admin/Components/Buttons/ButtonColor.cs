// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Bootstrap color of a button (e.g. <c>Primary</c> is the btn-primary or btn-outline-primary class).
/// </summary>
public enum ButtonColor
{
  /// <summary>
  /// Main action (e.g. saving).
  /// </summary>
  Primary,

  /// <summary>
  /// Secondary action (e.g. canceling).
  /// </summary>
  Secondary,

  /// <summary>
  /// Positive action.
  /// </summary>
  Success,

  /// <summary>
  /// Destructive action (e.g. deleting).
  /// </summary>
  Danger,

  /// <summary>
  /// Action that needs attention.
  /// </summary>
  Warning,

  /// <summary>
  /// Neutral action.
  /// </summary>
  Info,

  /// <summary>
  /// Light button (e.g. on a dark background).
  /// </summary>
  Light,

  /// <summary>
  /// Dark button (e.g. on a light background).
  /// </summary>
  Dark
}
