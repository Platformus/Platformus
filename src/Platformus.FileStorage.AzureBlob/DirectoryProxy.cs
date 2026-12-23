// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage.FileSystem;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;

namespace Platformus.FileStorage.AzureBlob;

/// <summary>
/// Directory in a container of Azure Blob Storage. The container has no directories, so it's the prefix of the blob
/// names (e.g. "products/"): the directory exists while there are blobs with the prefix, so an empty one doesn't exist
/// and isn't created.
/// Errors of the service are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class DirectoryProxy : IDirectoryProxy
{
  // The blobs are copied and deleted in parallel, as each of them is a separate request.
  private const int MaxDegreeOfParallelism = 8;

  private readonly BlobContainerClient containerClient;
  private readonly string rootPath;

  // Prefix of the blob names of the content (e.g. "products/"), empty for the container itself.
  private readonly string prefix;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <summary>
  /// Creates a directory proxy.
  /// </summary>
  /// <param name="containerClient">Container client.</param>
  /// <param name="rootPath">Path of the storage root inside the container (empty for the container itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <exception cref="InvalidPathException">The path contains ".." segments.</exception>
  public DirectoryProxy(BlobContainerClient containerClient, string rootPath, string relativePath)
  {
    ArgumentNullException.ThrowIfNull(containerClient);
    this.containerClient = containerClient;
    this.rootPath = Normalize(rootPath);
    this.RelativePath = Normalize(relativePath);
    this.prefix = string.Concat(new[] { this.rootPath, this.RelativePath }.Where(p => p.Length != 0).Select(p => p + '/'));
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The directory exists if there is any blob with its prefix (the container itself always exists).
  /// </remarks>
  public async Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    if (this.prefix.Length == 0)
      return true;

    try
    {
      await foreach (BlobItem _ in this.containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, this.prefix, cancellationToken))
        return true;

      return false;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Does nothing, as the directory exists once a file is written to it.
  /// </remarks>
  public Task CreateAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.CompletedTask;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The blobs are copied and then deleted, so it isn't atomic and takes the time proportional to the number of
  /// blobs. If they can't be copied, the copies are deleted (as far as it's possible) and the directory stays where
  /// it was.
  /// </remarks>
  public async Task MoveAsync(string destinationRelativePath, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationRelativePath);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    DirectoryProxy destination = new DirectoryProxy(this.containerClient, this.rootPath, destinationRelativePath);

    try
    {
      // The directory can't be moved to itself or inside itself, or replace an existing one.
      if (this.prefix.Length == 0 || destination.prefix.StartsWith(this.prefix, StringComparison.Ordinal) || await destination.ExistsAsync(cancellationToken))
        throw new FileStorageException(destination.GetLocation());

      List<string> names = await this.GetBlobNamesAsync(cancellationToken);

      if (names.Count == 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      ConcurrentBag<string> copiedNames = [];

      try
      {
        await Parallel.ForEachAsync(names, this.GetParallelOptions(cancellationToken), async (n, ct) => {
          string destinationName = destination.prefix + n[this.prefix.Length..];
          CopyFromUriOperation operation = await this.containerClient.GetBlobClient(destinationName).StartCopyFromUriAsync(this.containerClient.GetBlobClient(n).Uri, cancellationToken: ct);

          copiedNames.Add(destinationName);
          await operation.WaitForCompletionAsync(ct);
        });
      }

      catch
      {
        await this.TryDeleteBlobsAsync(copiedNames);
        throw;
      }

      await this.DeleteBlobsAsync(names, CancellationToken.None);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task DeleteAsync(bool recursive, CancellationToken cancellationToken = default)
  {
    try
    {
      List<string> names = await this.GetBlobNamesAsync(cancellationToken);

      if (names.Count == 0 && this.prefix.Length != 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      if (!recursive && names.Count != 0)
        throw new FileStorageException(this.GetLocation());

      await this.DeleteBlobsAsync(names, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<IEnumerable<IDirectoryProxy>> GetDirectoryProxiesAsync(CancellationToken cancellationToken = default)
  {
    return (await this.GetItemsAsync(cancellationToken))
      .Where(i => i.IsPrefix)
      .Select(i => new DirectoryProxy(this.containerClient, this.rootPath, $"{this.RelativePath}/{i.Prefix[this.prefix.Length..]}") as IDirectoryProxy)
      .ToList();
  }

  /// <inheritdoc/>
  public async Task<IEnumerable<IFileProxy>> GetFileProxiesAsync(CancellationToken cancellationToken = default)
  {
    return (await this.GetItemsAsync(cancellationToken))
      .Where(i => i.IsBlob && i.Blob.Name != this.prefix)
      .Select(i => new FileProxy(this.containerClient, this.rootPath, this.RelativePath, i.Blob.Name[this.prefix.Length..], i.Blob.Properties.ContentLength ?? 0) as IFileProxy)
      .ToList();
  }

  // Normalizes a relative path to the form of the blob names: "/" separators, no leading or trailing ones.
  internal static string Normalize(string? path)
  {
    return PathNormalizer.Normalize(path ?? string.Empty).Replace(Path.DirectorySeparatorChar, '/');
  }

  private string GetLocation()
  {
    return $"{this.containerClient.Uri.AbsoluteUri.TrimEnd('/')}/{this.prefix}";
  }

  // Returns the names of all the blobs of the directory, with the ones of the subdirectories. They are listed before
  // they are changed, as the listing is paged.
  private async Task<List<string>> GetBlobNamesAsync(CancellationToken cancellationToken)
  {
    List<string> names = [];

    await foreach (BlobItem blob in this.containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, this.prefix, cancellationToken))
      names.Add(blob.Name);

    return names;
  }

  private ParallelOptions GetParallelOptions(CancellationToken cancellationToken)
  {
    return new ParallelOptions { MaxDegreeOfParallelism = MaxDegreeOfParallelism, CancellationToken = cancellationToken };
  }

  // Deletes the copies after a failed move, ignoring the errors, as it's done while handling another error.
  private async Task TryDeleteBlobsAsync(IEnumerable<string> names)
  {
    try
    {
      await this.DeleteBlobsAsync(names, CancellationToken.None);
    }

    catch (Exception)
    {
    }
  }

  private async Task DeleteBlobsAsync(IEnumerable<string> names, CancellationToken cancellationToken)
  {
    await Parallel.ForEachAsync(names, this.GetParallelOptions(cancellationToken), async (n, ct) => {
      await this.containerClient.GetBlobClient(n).DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: ct);
    });
  }

  // Returns the blobs of the directory itself and the prefixes of its subdirectories (e.g. "products/shoes/").
  private async Task<List<BlobHierarchyItem>> GetItemsAsync(CancellationToken cancellationToken)
  {
    try
    {
      List<BlobHierarchyItem> items = [];

      await foreach (BlobHierarchyItem item in this.containerClient.GetBlobsByHierarchyAsync(BlobTraits.None, BlobStates.None, "/", this.prefix, cancellationToken))
        items.Add(item);

      if (items.Count == 0 && this.prefix.Length != 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      return items;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  // Wraps an error of the service into the matching file storage exception.
  private FileStorageException Exception(Exception e)
  {
    switch (e)
    {
      case RequestFailedException { Status: 403 }:
      case AuthenticationFailedException:
        return new AccessDeniedException(this.GetLocation(), e);
      default:
        return new FileStorageException(this.GetLocation(), e);
    }
  }
}
