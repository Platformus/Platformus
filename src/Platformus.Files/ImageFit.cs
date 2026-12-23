// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Files;

/// <summary>
/// How the image fits the requested width and height (if both of them are set).
/// </summary>
public enum ImageFit
{
  /// <summary>
  /// The image fills the size, the extra parts (at the edges) are cut off.
  /// </summary>
  Cover,

  /// <summary>
  /// The image fits inside the size, keeping all of it.
  /// </summary>
  Contain
}
