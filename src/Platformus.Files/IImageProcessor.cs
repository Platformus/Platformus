// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Files;

/// <summary>
/// Crops and resizes the images delivered by the file endpoint (see <see cref="ImageRequest"/>).
/// The default implementation is <see cref="ImageSharpImageProcessor"/>, another one (e.g. based on a different
/// library) can be registered instead of it before or after <c>AddPlatformusFiles</c> is called.
/// </summary>
public interface IImageProcessor
{
  /// <summary>
  /// Processes the image, keeping its format.
  /// </summary>
  /// <param name="input">Original image (a seekable stream).</param>
  /// <param name="request">Processing.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Processed image (at the start), or <c>null</c> if it can't be processed (e.g. it's corrupted or too large), then
  /// the original one is delivered.
  /// </returns>
  /// <exception cref="ArgumentException">The crop area is outside the image.</exception>
  Task<MemoryStream?> ProcessAsync(Stream input, ImageRequest request, CancellationToken cancellationToken = default);
}
