// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;
using FileNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.FileNotFoundException;
using PathTooLongException = Platformus.Core.Domain.Services.Abstractions.FileStorage.PathTooLongException;

namespace Platformus.Core.Domain.Services.FileStorage.FileSystem;

/// <summary>
/// File in the local file system storage.
/// System I/O exceptions are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class FileProxy : IFileProxy
{
  private readonly string rootPath;
  private readonly string filepath;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <inheritdoc/>
  public string Filename { get; private set; }

  /// <inheritdoc/>
  public long Size { get; private set; } = 0;

  /// <summary>
  /// Creates a file proxy.
  /// </summary>
  /// <param name="rootPath">Storage root path, can be relative to the current directory.</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <exception cref="ArgumentException">The root path or filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(string rootPath, string relativePath, string filename)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    PathNormalizer.ValidateFilename(filename);
    this.RelativePath = PathNormalizer.Normalize(relativePath);
    this.Filename = filename;
    this.rootPath = PathNormalizer.GetRootPath(rootPath);
    this.filepath = PathNormalizer.Combine(this.rootPath, this.RelativePath, this.Filename);
  }

  /// <summary>
  /// Creates a file proxy with a known size (e.g. when a directory is listed).
  /// </summary>
  /// <param name="rootPath">Storage root path, can be relative to the current directory.</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <param name="size">Size in bytes.</param>
  /// <exception cref="ArgumentException">The root path or filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(string rootPath, string relativePath, string filename, long size) : this(rootPath, relativePath, filename)
  {
    this.Size = size;
  }

  /// <inheritdoc/>
  public Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(File.Exists(this.filepath));
  }

  /// <inheritdoc/>
  public Task<DateTime?> GetLastModifiedAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(File.Exists(this.filepath) ? File.GetLastWriteTimeUtc(this.filepath) : (DateTime?)null);
  }

  /// <inheritdoc/>
  public Task<Stream> ReadStreamAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      // The file can be deleted while it's read (e.g. downloaded), it's removed when the last reader closes it then
      // (Windows doesn't allow it otherwise, and the content of a deleted file would stay in the storage).
      Stream stream = File.Open(this.filepath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

      return Task.FromResult(stream);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<byte[]> ReadBytesAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      return await File.ReadAllBytesAsync(this.filepath, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<string> ReadTextAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      return await File.ReadAllTextAsync(this.filepath, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task WriteStreamAsync(Stream inputStream, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentNullException.ThrowIfNull(inputStream);

    try
    {
      this.CreateDirectory();
      using (Stream outputStream = File.Create(this.filepath))
        await inputStream.CopyToAsync(outputStream, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task WriteBytesAsync(byte[] bytes, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentNullException.ThrowIfNull(bytes);

    try
    {
      this.CreateDirectory();
      await File.WriteAllBytesAsync(this.filepath, bytes, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task WriteTextAsync(string text, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentNullException.ThrowIfNull(text);

    try
    {
      this.CreateDirectory();
      await File.WriteAllTextAsync(this.filepath, text, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task MoveAsync(string destinationRelativePath, string destinationFilename, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilename);
    PathNormalizer.ValidateFilename(destinationFilename);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    string destinationFilepath = PathNormalizer.Combine(this.rootPath, PathNormalizer.Normalize(destinationRelativePath), destinationFilename);

    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(destinationFilepath)!);
      File.Move(this.filepath, destinationFilepath);
      return Task.CompletedTask;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task DeleteAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      if (!File.Exists(this.filepath))
        throw new FileNotFoundException(this.filepath);

      File.Delete(this.filepath);
      return Task.CompletedTask;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  // Creates the directory of the file if it doesn't exist yet.
  private void CreateDirectory()
  {
    Directory.CreateDirectory(Path.GetDirectoryName(this.filepath)!);
  }

  // Wraps a system I/O exception into the matching file storage one.
  private Exception Exception(Exception e)
  {
    switch (e)
    {
      case UnauthorizedAccessException:
        return new AccessDeniedException(this.filepath, e);
      case System.IO.DirectoryNotFoundException:
        return new DirectoryNotFoundException(this.filepath, e);
      case System.IO.FileNotFoundException:
        return new FileNotFoundException(this.filepath, e);
      case System.IO.PathTooLongException:
        return new PathTooLongException(this.filepath, e);
      default:
        return new FileStorageException(this.filepath, e);
    }
  }
}
