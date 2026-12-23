// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Timings of the Bootstrap transitions. An element is rendered without the "show" class first, and the class is
/// added a frame later (so the browser animates the change); when it is hidden, it is removed after its transition ends.
/// </summary>
public static class Transitions
{
  /// <summary>
  /// How long to wait before the "show" class is added (the browser must render the initial state first).
  /// </summary>
  public static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(20);

  /// <summary>
  /// Duration of the fade transition (the backdrops, the toasts).
  /// </summary>
  public static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(150);

  /// <summary>
  /// Duration of the slide transition (the modal dialogs, the side panels).
  /// </summary>
  public static readonly TimeSpan Slide = TimeSpan.FromMilliseconds(300);
}
