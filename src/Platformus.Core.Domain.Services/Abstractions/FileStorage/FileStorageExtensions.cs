// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Extensions of <see cref="IFileStorage"/>.
/// </summary>
public static class FileStorageExtensions
{
  /// <summary>
  /// Creates a file proxy by the filepath without accessing the storage.
  /// </summary>
  /// <param name="fileStorage">File storage.</param>
  /// <param name="filepath">
  /// The filepath relative to the storage root (e.g. "/products/red-sneakers.jpg", the leading slash is optional).
  /// </param>
  /// <returns>File proxy.</returns>
  /// <exception cref="InvalidPathException">The filepath is invalid (e.g. it points outside the storage).</exception>
  public static IFileProxy CreateFileProxy(this IFileStorage fileStorage, string filepath)
  {
    string relativePath = filepath.TrimStart('/');
    int index = relativePath.LastIndexOf('/');

    return fileStorage.CreateFileProxy(index == -1 ? string.Empty : relativePath[..index], relativePath[(index + 1)..]);
  }
}
