// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// File in the file storage. Creating a proxy doesn't access the storage, so the file may not exist.
/// </summary>
public interface IFileProxy
{
  /// <summary>
  /// Normalized path of the file directory relative to the storage root.
  /// </summary>
  string RelativePath { get; }

  /// <summary>
  /// Filename with extension.
  /// </summary>
  string Filename { get; }

  /// <summary>
  /// Size in bytes.
  /// Known only for the proxies returned by <see cref="IDirectoryProxy.GetFileProxiesAsync"/>, otherwise 0.
  /// </summary>
  long Size { get; }

  /// <summary>
  /// Checks whether the file exists.
  /// </summary>
  /// <returns><c>true</c> if it exists.</returns>
  Task<bool> ExistsAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Gets the time the file was last modified.
  /// </summary>
  /// <returns>Modification time (UTC), or <c>null</c> if the file doesn't exist.</returns>
  Task<DateTime?> GetLastModifiedAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Opens the file for reading. Other readers aren't blocked.
  /// </summary>
  /// <returns>Stream to read. The caller must dispose it.</returns>
  /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
  Task<Stream> ReadStreamAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Reads the whole file.
  /// </summary>
  /// <returns>File content.</returns>
  /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
  Task<byte[]> ReadBytesAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Reads the whole file as text (UTF-8, unless there is another BOM).
  /// </summary>
  /// <returns>File content.</returns>
  /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
  Task<string> ReadTextAsync(CancellationToken cancellationToken = default);

  /// <summary>
  /// Writes the stream to the file, creating the directory if needed and replacing the existing file.
  /// </summary>
  /// <param name="inputStream">Stream to copy from its current position.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task WriteStreamAsync(Stream inputStream, CancellationToken cancellationToken = default);

  /// <summary>
  /// Writes the bytes to the file, creating the directory if needed and replacing the existing file.
  /// </summary>
  /// <param name="bytes">Content to write.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task WriteBytesAsync(byte[] bytes, CancellationToken cancellationToken = default);

  /// <summary>
  /// Writes the text to the file as UTF-8, creating the directory if needed and replacing the existing file.
  /// </summary>
  /// <param name="text">Text to write.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  Task WriteTextAsync(string text, CancellationToken cancellationToken = default);

  /// <summary>
  /// Moves (or renames) the file, creating the destination directory if needed.
  /// </summary>
  /// <param name="destinationRelativePath">New directory path relative to the storage root.</param>
  /// <param name="destinationFilename">New file name with extension, without directory separators.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <exception cref="InvalidPathException">The destination is invalid or outside the storage.</exception>
  /// <exception cref="FileStorageException">
  /// The file can't be moved (e.g. it doesn't exist or the destination exists).
  /// </exception>
  Task MoveAsync(string destinationRelativePath, string destinationFilename, CancellationToken cancellationToken = default);

  /// <summary>
  /// Deletes the file.
  /// </summary>
  /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
  Task DeleteAsync(CancellationToken cancellationToken = default);
}
