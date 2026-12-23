// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Type of a badge that sets its color.
/// <c>Default</c> is the neutral one (e.g. a culture or a type), the others are the Bootstrap colors (e.g.
/// <c>Success</c> is text-bg-success).
/// </summary>
public enum BadgeType
{
  /// <summary>
  /// Neutral badge (e.g. a culture or a type).
  /// </summary>
  Default,

  /// <summary>
  /// Main badge.
  /// </summary>
  Primary,

  /// <summary>
  /// Positive state (e.g. published).
  /// </summary>
  Success,

  /// <summary>
  /// State that needs attention.
  /// </summary>
  Warning,

  /// <summary>
  /// Negative state (e.g. an error).
  /// </summary>
  Danger
}
