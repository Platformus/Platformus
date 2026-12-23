// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Directory in the file storage. Creating a proxy doesn't access the storage, so the directory may not exist.
/// </summary>
public interface IDirectoryProxy
{
  /// <summary>
  /// Normalized path relative to the storage root.
  /// </summary>
  string RelativePath { get; }

  /// <summary>
  /// Checks whether the directory exists.
  /// </summary>
  /// <returns><c>true</c> if it exists.</returns>
  Task<bool> ExistsAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Creates the directory with the missing parent ones. Does nothing if it already exists.
  /// </summary>
  /// <exception cref="FileStorageException">The directory can't be created.</exception>
  Task CreateAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Moves (or renames) the directory with its content, creating the missing parent directories of the destination.
  /// </summary>
  /// <param name="destinationRelativePath">New path relative to the storage root.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <exception cref="InvalidPathException">The destination is outside the storage.</exception>
  /// <exception cref="FileStorageException">
  /// The directory can't be moved (e.g. it doesn't exist or the destination exists).
  /// </exception>
  Task MoveAsync(string destinationRelativePath, CancellationToken cancellationToken = default);

  /// <summary>
  /// Deletes the directory.
  /// </summary>
  /// <param name="recursive">
  /// Whether to delete the content too. Otherwise only an empty directory can be deleted.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <exception cref="FileStorageException">
  /// The directory can't be deleted (e.g. it doesn't exist or isn't empty).
  /// </exception>
  Task DeleteAsync(bool recursive, CancellationToken cancellationToken = default);

  /// <summary>
  /// Returns the subdirectories (not recursively).
  /// </summary>
  /// <returns>Subdirectory proxies.</returns>
  /// <exception cref="DirectoryNotFoundException">The directory doesn't exist.</exception>
  Task<IEnumerable<IDirectoryProxy>> GetDirectoryProxiesAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Returns the files of the directory (not of the subdirectories).
  /// </summary>
  /// <returns>File proxies with known sizes.</returns>
  /// <exception cref="DirectoryNotFoundException">The directory doesn't exist.</exception>
  Task<IEnumerable<IFileProxy>> GetFileProxiesAsync(CancellationToken cancellationToken = default);
}
