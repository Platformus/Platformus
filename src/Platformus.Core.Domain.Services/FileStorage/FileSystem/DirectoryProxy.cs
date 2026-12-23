// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;
using PathTooLongException = Platformus.Core.Domain.Services.Abstractions.FileStorage.PathTooLongException;

namespace Platformus.Core.Domain.Services.FileStorage.FileSystem;

/// <summary>
/// Directory in the local file system storage.
/// System I/O exceptions are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class DirectoryProxy : IDirectoryProxy
{
  private readonly string rootPath;
  private readonly string path;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <summary>
  /// Creates a directory proxy.
  /// </summary>
  /// <param name="rootPath">Storage root path, can be relative to the current directory.</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <exception cref="ArgumentException">The root path is empty.</exception>
  /// <exception cref="InvalidPathException">The path points outside the storage.</exception>
  public DirectoryProxy(string rootPath, string relativePath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);
    this.RelativePath = PathNormalizer.Normalize(relativePath);
    this.rootPath = PathNormalizer.GetRootPath(rootPath);
    this.path = PathNormalizer.Combine(this.rootPath, this.RelativePath);
  }

  /// <inheritdoc/>
  public Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(Directory.Exists(this.path));
  }

  /// <inheritdoc/>
  public Task CreateAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      Directory.CreateDirectory(this.path);
      return Task.CompletedTask;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task MoveAsync(string destinationRelativePath, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationRelativePath);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    string destinationPath = PathNormalizer.Combine(this.rootPath, PathNormalizer.Normalize(destinationRelativePath));

    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
      Directory.Move(this.path, destinationPath);
      return Task.CompletedTask;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task DeleteAsync(bool recursive, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      Directory.Delete(this.path, recursive);
      return Task.CompletedTask;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task<IEnumerable<IDirectoryProxy>> GetDirectoryProxiesAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      return Task.FromResult(
        new DirectoryInfo(this.path).GetDirectories().Select(
          d => new DirectoryProxy(this.rootPath, Path.GetRelativePath(this.rootPath, d.FullName)) as IDirectoryProxy
        )
      );
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task<IEnumerable<IFileProxy>> GetFileProxiesAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    try
    {
      return Task.FromResult(
        new DirectoryInfo(this.path).GetFiles().Select(
          f => {
            return new FileProxy(this.rootPath, Path.GetRelativePath(this.rootPath, f.DirectoryName!), f.Name, f.Length) as IFileProxy;
          }
        )
      );
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  // Wraps a system I/O exception into the matching file storage one.
  private Exception Exception(Exception e)
  {
    switch (e)
    {
      case UnauthorizedAccessException:
        return new AccessDeniedException(this.path, e);
      case System.IO.DirectoryNotFoundException:
        return new DirectoryNotFoundException(this.path, e);
      case System.IO.PathTooLongException:
        return new PathTooLongException(this.path, e);
      default:
        return new FileStorageException(this.path, e);
    }
  }
}
