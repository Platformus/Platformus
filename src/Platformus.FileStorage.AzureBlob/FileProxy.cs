// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage.FileSystem;
using FileNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.FileNotFoundException;

namespace Platformus.FileStorage.AzureBlob;

/// <summary>
/// File in a container of Azure Blob Storage, stored as the blob with the name made from its path (e.g.
/// "products/red-sneakers.jpg").
/// Errors of the service are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class FileProxy : IFileProxy
{
  private readonly BlobContainerClient containerClient;
  private readonly string rootPath;
  private readonly BlobClient blobClient;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <inheritdoc/>
  public string Filename { get; private set; }

  /// <inheritdoc/>
  public long Size { get; private set; } = 0;

  /// <summary>
  /// Creates a file proxy.
  /// </summary>
  /// <param name="containerClient">Container client.</param>
  /// <param name="rootPath">Path of the storage root inside the container (empty for the container itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <exception cref="ArgumentException">The filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(BlobContainerClient containerClient, string rootPath, string relativePath, string filename)
  {
    ArgumentNullException.ThrowIfNull(containerClient);
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    PathNormalizer.ValidateFilename(filename);
    this.containerClient = containerClient;
    this.rootPath = DirectoryProxy.Normalize(rootPath);
    this.RelativePath = DirectoryProxy.Normalize(relativePath);
    this.Filename = filename;
    this.blobClient = containerClient.GetBlobClient(string.Join('/', new[] { this.rootPath, this.RelativePath, this.Filename }.Where(p => p.Length != 0)));
  }

  /// <summary>
  /// Creates a file proxy with a known size (e.g. when a directory is listed).
  /// </summary>
  /// <param name="containerClient">Container client.</param>
  /// <param name="rootPath">Path of the storage root inside the container (empty for the container itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <param name="size">Size in bytes.</param>
  /// <exception cref="ArgumentException">The filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(BlobContainerClient containerClient, string rootPath, string relativePath, string filename, long size) : this(containerClient, rootPath, relativePath, filename)
  {
    this.Size = size;
  }

  /// <inheritdoc/>
  public async Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      return await this.blobClient.ExistsAsync(cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<DateTime?> GetLastModifiedAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      BlobProperties properties = await this.blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);

      return properties.LastModified.UtcDateTime;
    }

    catch (RequestFailedException e) when (e.Status == 404 && e.ErrorCode != BlobErrorCode.ContainerNotFound)
    {
      return null;
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The stream can seek, so the ranges of the file can be delivered (e.g. to play a video). The blob is downloaded by
  /// parts when the stream is read.
  /// </remarks>
  public async Task<Stream> ReadStreamAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      return await this.blobClient.OpenReadAsync(new BlobOpenReadOptions(allowModifications: false), cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<byte[]> ReadBytesAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      BlobDownloadResult result = await this.blobClient.DownloadContentAsync(cancellationToken);

      return result.Content.ToArray();
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<string> ReadTextAsync(CancellationToken cancellationToken = default)
  {
    using MemoryStream stream = new MemoryStream(await this.ReadBytesAsync(cancellationToken), writable: false);
    using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

    return await streamReader.ReadToEndAsync(cancellationToken);
  }

  /// <inheritdoc/>
  public async Task WriteStreamAsync(Stream inputStream, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(inputStream);

    try
    {
      await this.blobClient.UploadAsync(inputStream, overwrite: true, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task WriteBytesAsync(byte[] bytes, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(bytes);

    try
    {
      await this.blobClient.UploadAsync(BinaryData.FromBytes(bytes), overwrite: true, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public Task WriteTextAsync(string text, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(text);
    return this.WriteBytesAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The blob is copied and then deleted.
  /// </remarks>
  public async Task MoveAsync(string destinationRelativePath, string destinationFilename, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilename);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    FileProxy destination = new FileProxy(this.containerClient, this.rootPath, destinationRelativePath, destinationFilename);

    if (destination.blobClient.Name == this.blobClient.Name) return;

    if (!await this.ExistsAsync(cancellationToken))
      throw new FileNotFoundException(this.GetLocation());

    if (await destination.ExistsAsync(cancellationToken))
      throw new FileStorageException(destination.GetLocation());

    try
    {
      // The copy inside the account is usually completed at once, otherwise it's awaited.
      CopyFromUriOperation operation = await destination.blobClient.StartCopyFromUriAsync(this.blobClient.Uri, cancellationToken: cancellationToken);

      await operation.WaitForCompletionAsync(cancellationToken);
      await this.blobClient.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: CancellationToken.None);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task DeleteAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      await this.blobClient.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  private string GetLocation()
  {
    return this.blobClient.Uri.AbsoluteUri;
  }

  // Wraps an error of the service into the matching file storage exception.
  private FileStorageException Exception(Exception e)
  {
    switch (e)
    {
      case RequestFailedException { Status: 404, ErrorCode: "BlobNotFound" }:
        return new FileNotFoundException(this.GetLocation(), e);
      case RequestFailedException { Status: 403 }:
      case AuthenticationFailedException:
        return new AccessDeniedException(this.GetLocation(), e);
      default:
        return new FileStorageException(this.GetLocation(), e);
    }
  }
}
