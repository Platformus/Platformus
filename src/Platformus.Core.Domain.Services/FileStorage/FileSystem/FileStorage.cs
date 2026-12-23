// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;

namespace Platformus.Core.Domain.Services.FileStorage.FileSystem;

/// <summary>
/// File storage in a local directory set by <see cref="FileStorageOptions.RootPath"/> (<see cref="DefaultRootPath"/> if
/// it isn't set). It's the storage by default, so the files are stored somewhere without any configuration.
/// </summary>
public class FileStorage : IFileStorage
{
  /// <summary>
  /// Directory the files are stored in if <see cref="FileStorageOptions.RootPath"/> isn't set, relative to the current
  /// directory.
  /// </summary>
  public const string DefaultRootPath = "files";

  private readonly string rootPath;

  /// <summary>
  /// Creates the storage.
  /// </summary>
  public FileStorage(IOptions<FileStorageOptions> options)
  {
    this.rootPath = string.IsNullOrWhiteSpace(options.Value.RootPath) ? DefaultRootPath : options.Value.RootPath;
  }

  /// <inheritdoc/>
  public IDirectoryProxy CreateDirectoryProxy(string relativePath)
  {
    return new DirectoryProxy(this.rootPath, relativePath);
  }

  /// <inheritdoc/>
  public IFileProxy CreateFileProxy(string relativePath, string filename)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    return new FileProxy(this.rootPath, relativePath, filename);
  }
}
