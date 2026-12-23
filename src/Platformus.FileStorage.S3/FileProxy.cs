// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage.FileSystem;
using AccessDeniedException = Platformus.Core.Domain.Services.Abstractions.FileStorage.AccessDeniedException;
using FileNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.FileNotFoundException;

namespace Platformus.FileStorage.S3;

/// <summary>
/// File in an S3 bucket, stored as the object with the key made from its path (e.g. "products/red-sneakers.jpg").
/// Errors of the service are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class FileProxy : IFileProxy
{
  private readonly IAmazonS3 s3Client;
  private readonly string bucketName;
  private readonly string rootPath;
  private readonly string key;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <inheritdoc/>
  public string Filename { get; private set; }

  /// <inheritdoc/>
  public long Size { get; private set; } = 0;

  /// <summary>
  /// Creates a file proxy.
  /// </summary>
  /// <param name="s3Client">S3 client.</param>
  /// <param name="bucketName">Name of the bucket.</param>
  /// <param name="rootPath">Path of the storage root inside the bucket (empty for the bucket itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <exception cref="ArgumentException">The bucket name or filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(IAmazonS3 s3Client, string bucketName, string rootPath, string relativePath, string filename)
  {
    ArgumentNullException.ThrowIfNull(s3Client);
    ArgumentException.ThrowIfNullOrWhiteSpace(bucketName);
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    PathNormalizer.ValidateFilename(filename);
    this.s3Client = s3Client;
    this.bucketName = bucketName;
    this.rootPath = DirectoryProxy.Normalize(rootPath);
    this.RelativePath = DirectoryProxy.Normalize(relativePath);
    this.Filename = filename;
    this.key = string.Join('/', new[] { this.rootPath, this.RelativePath, this.Filename }.Where(p => p.Length != 0));
  }

  /// <summary>
  /// Creates a file proxy with a known size (e.g. when a directory is listed).
  /// </summary>
  /// <param name="s3Client">S3 client.</param>
  /// <param name="bucketName">Name of the bucket.</param>
  /// <param name="rootPath">Path of the storage root inside the bucket (empty for the bucket itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <param name="filename">File name with extension, without directory separators.</param>
  /// <param name="size">Size in bytes.</param>
  /// <exception cref="ArgumentException">The bucket name or filename is empty.</exception>
  /// <exception cref="InvalidPathException">The path or filename is invalid.</exception>
  public FileProxy(IAmazonS3 s3Client, string bucketName, string rootPath, string relativePath, string filename, long size) : this(s3Client, bucketName, rootPath, relativePath, filename)
  {
    this.Size = size;
  }

  /// <inheritdoc/>
  public async Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    return await this.GetMetadataAsync(cancellationToken) != null;
  }

  /// <inheritdoc/>
  public async Task<DateTime?> GetLastModifiedAsync(CancellationToken cancellationToken = default)
  {
    return (await this.GetMetadataAsync(cancellationToken))?.LastModified?.ToUniversalTime();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The stream can seek, so the ranges of the file can be delivered (e.g. to play a video). The object is requested
  /// when the stream is read, from the current position.
  /// </remarks>
  public async Task<Stream> ReadStreamAsync(CancellationToken cancellationToken = default)
  {
    GetObjectMetadataResponse metadata = await this.GetMetadataAsync(cancellationToken) ?? throw new FileNotFoundException(this.GetLocation());

    return new ObjectStream(this.s3Client, this.bucketName, this.key, metadata.ContentLength);
  }

  /// <inheritdoc/>
  public async Task<byte[]> ReadBytesAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      using GetObjectResponse response = await this.s3Client.GetObjectAsync(this.bucketName, this.key, cancellationToken);
      using MemoryStream memoryStream = new MemoryStream();

      await response.ResponseStream.CopyToAsync(memoryStream, cancellationToken);
      return memoryStream.ToArray();
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<string> ReadTextAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      using GetObjectResponse response = await this.s3Client.GetObjectAsync(this.bucketName, this.key, cancellationToken);
      using StreamReader streamReader = new StreamReader(response.ResponseStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

      return await streamReader.ReadToEndAsync(cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  /// <remarks>
  /// A stream that can't seek is buffered to a temporary file first, as the size of the object must be sent before
  /// its content.
  /// </remarks>
  public async Task WriteStreamAsync(Stream inputStream, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(inputStream);

    Stream? bufferStream = null;

    try
    {
      if (!inputStream.CanSeek)
      {
        bufferStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        await inputStream.CopyToAsync(bufferStream, cancellationToken);
        bufferStream.Position = 0;
      }

      Stream stream = bufferStream ?? inputStream;
      PutObjectRequest request = new PutObjectRequest {
        BucketName = this.bucketName,
        Key = this.key,
        InputStream = stream,
        AutoCloseStream = false,
        AutoResetStreamPosition = false
      };

      request.Headers.ContentLength = stream.Length - stream.Position;
      await this.s3Client.PutObjectAsync(request, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }

    finally
    {
      if (bufferStream != null)
        await bufferStream.DisposeAsync();
    }
  }

  /// <inheritdoc/>
  public async Task WriteBytesAsync(byte[] bytes, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(bytes);

    using MemoryStream stream = new MemoryStream(bytes, writable: false);

    await this.WriteStreamAsync(stream, cancellationToken);
  }

  /// <inheritdoc/>
  public Task WriteTextAsync(string text, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(text);
    return this.WriteBytesAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The object is copied and then deleted.
  /// </remarks>
  public async Task MoveAsync(string destinationRelativePath, string destinationFilename, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilename);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    FileProxy destination = new FileProxy(this.s3Client, this.bucketName, this.rootPath, destinationRelativePath, destinationFilename);

    if (destination.key == this.key) return;

    if (!await this.ExistsAsync(cancellationToken))
      throw new FileNotFoundException(this.GetLocation());

    if (await destination.ExistsAsync(cancellationToken))
      throw new FileStorageException(destination.GetLocation());

    try
    {
      await this.s3Client.CopyObjectAsync(this.bucketName, this.key, this.bucketName, destination.key, cancellationToken);
      await this.s3Client.DeleteObjectAsync(this.bucketName, this.key, CancellationToken.None);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task DeleteAsync(CancellationToken cancellationToken = default)
  {
    // The service deletes a missing object without an error, so it's checked.
    if (!await this.ExistsAsync(cancellationToken))
      throw new FileNotFoundException(this.GetLocation());

    try
    {
      await this.s3Client.DeleteObjectAsync(this.bucketName, this.key, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  private string GetLocation()
  {
    return $"s3://{this.bucketName}/{this.key}";
  }

  // Gets the size and the modification time of the object, or null if it doesn't exist.
  private async Task<GetObjectMetadataResponse?> GetMetadataAsync(CancellationToken cancellationToken)
  {
    try
    {
      return await this.s3Client.GetObjectMetadataAsync(this.bucketName, this.key, cancellationToken);
    }

    catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
    {
      return null;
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
      // The missing bucket is the error of the configuration, not of the file.
      case AmazonServiceException { StatusCode: HttpStatusCode.NotFound } se when se.ErrorCode != "NoSuchBucket":
        return new FileNotFoundException(this.GetLocation(), e);
      case AmazonServiceException { StatusCode: HttpStatusCode.Forbidden }:
        return new AccessDeniedException(this.GetLocation(), e);
      default:
        return new FileStorageException(this.GetLocation(), e);
    }
  }
}
