// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// File storage (e.g. a directory in the file system). Files and directories are accessed through proxies.
/// </summary>
public interface IFileStorage
{
  /// <summary>
  /// Creates a directory proxy without accessing the storage.
  /// </summary>
  /// <param name="relativePath">Path relative to the storage root (empty for the root itself).</param>
  /// <returns>Directory proxy.</returns>
  /// <exception cref="InvalidPathException">The path contains ".." segments or points outside the storage.</exception>
  IDirectoryProxy CreateDirectoryProxy(string relativePath);

  /// <summary>
  /// Creates a file proxy without accessing the storage.
  /// </summary>
  /// <param name="relativePath">Directory path relative to the storage root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <returns>File proxy.</returns>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  IFileProxy CreateFileProxy(string relativePath, string filename);
}
