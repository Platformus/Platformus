// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage.FileSystem;
using AccessDeniedException = Platformus.Core.Domain.Services.Abstractions.FileStorage.AccessDeniedException;
using DirectoryNotFoundException = Platformus.Core.Domain.Services.Abstractions.FileStorage.DirectoryNotFoundException;

namespace Platformus.FileStorage.S3;

/// <summary>
/// Directory in an S3 bucket. The bucket has no directories, so it's the prefix of the keys (e.g. "products/"): the
/// directory exists while there are objects with the prefix, so an empty one doesn't exist and isn't created.
/// Errors of the service are wrapped into <see cref="FileStorageException"/> and its subclasses.
/// </summary>
public class DirectoryProxy : IDirectoryProxy
{
  // The objects are copied and deleted in parallel, as each of them is a separate request.
  private const int MaxDegreeOfParallelism = 8;

  private readonly IAmazonS3 s3Client;
  private readonly string bucketName;
  private readonly string rootPath;

  // Prefix of the keys of the content (e.g. "products/"), empty for the bucket itself.
  private readonly string prefix;

  /// <inheritdoc/>
  public string RelativePath { get; private set; }

  /// <summary>
  /// Creates a directory proxy.
  /// </summary>
  /// <param name="s3Client">S3 client.</param>
  /// <param name="bucketName">Name of the bucket.</param>
  /// <param name="rootPath">Path of the storage root inside the bucket (empty for the bucket itself).</param>
  /// <param name="relativePath">Directory path relative to the root.</param>
  /// <exception cref="InvalidPathException">The path contains ".." segments.</exception>
  public DirectoryProxy(IAmazonS3 s3Client, string bucketName, string rootPath, string relativePath)
  {
    ArgumentNullException.ThrowIfNull(s3Client);
    ArgumentException.ThrowIfNullOrWhiteSpace(bucketName);
    this.s3Client = s3Client;
    this.bucketName = bucketName;
    this.rootPath = Normalize(rootPath);
    this.RelativePath = Normalize(relativePath);
    this.prefix = string.Concat(new[] { this.rootPath, this.RelativePath }.Where(p => p.Length != 0).Select(p => p + '/'));
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The directory exists if there is any object with its prefix (the bucket itself always exists).
  /// </remarks>
  public async Task<bool> ExistsAsync(CancellationToken cancellationToken = default)
  {
    if (this.prefix.Length == 0)
      return true;

    try
    {
      ListObjectsV2Request request = new ListObjectsV2Request { BucketName = this.bucketName, Prefix = this.prefix, MaxKeys = 1 };
      ListObjectsV2Response response = await this.s3Client.ListObjectsV2Async(request, cancellationToken);

      return response.S3Objects?.Count > 0;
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
  /// The objects are copied and then deleted, so it isn't atomic and takes the time proportional to the number of
  /// objects. If they can't be copied, the copies are deleted (as far as it's possible) and the directory stays where
  /// it was.
  /// </remarks>
  public async Task MoveAsync(string destinationRelativePath, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(destinationRelativePath);

    // The destination is checked before moving, so InvalidPathException isn't wrapped into the general one.
    DirectoryProxy destination = new DirectoryProxy(this.s3Client, this.bucketName, this.rootPath, destinationRelativePath);

    try
    {
      // The directory can't be moved to itself or inside itself, or replace an existing one.
      if (this.prefix.Length == 0 || destination.prefix.StartsWith(this.prefix, StringComparison.Ordinal) || await destination.ExistsAsync(cancellationToken))
        throw new FileStorageException(destination.GetLocation());

      List<string> keys = [.. (await this.ListAsync(recursive: true, cancellationToken)).Objects.Select(o => o.Key)];

      if (keys.Count == 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      ConcurrentBag<string> copiedKeys = [];

      try
      {
        await Parallel.ForEachAsync(keys, this.GetParallelOptions(cancellationToken), async (k, ct) => {
          string destinationKey = destination.prefix + k[this.prefix.Length..];

          await this.s3Client.CopyObjectAsync(this.bucketName, k, this.bucketName, destinationKey, ct);
          copiedKeys.Add(destinationKey);
        });
      }

      catch
      {
        await this.TryDeleteObjectsAsync(copiedKeys);
        throw;
      }

      await this.DeleteObjectsAsync(keys, CancellationToken.None);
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
      List<string> keys = [.. (await this.ListAsync(recursive: true, cancellationToken)).Objects.Select(o => o.Key)];

      if (keys.Count == 0 && this.prefix.Length != 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      // The empty object with the key of the directory (the S3 console creates the folders so) isn't its content.
      if (!recursive && keys.Any(k => k != this.prefix))
        throw new FileStorageException(this.GetLocation());

      await this.DeleteObjectsAsync(keys, cancellationToken);
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<IEnumerable<IDirectoryProxy>> GetDirectoryProxiesAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      (List<S3Object> objects, List<string> prefixes) = await this.ListAsync(recursive: false, cancellationToken);

      if (objects.Count == 0 && prefixes.Count == 0 && this.prefix.Length != 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      return prefixes.Select(p => new DirectoryProxy(this.s3Client, this.bucketName, this.rootPath, $"{this.RelativePath}/{p[this.prefix.Length..]}") as IDirectoryProxy).ToList();
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  /// <inheritdoc/>
  public async Task<IEnumerable<IFileProxy>> GetFileProxiesAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      (List<S3Object> objects, List<string> prefixes) = await this.ListAsync(recursive: false, cancellationToken);

      if (objects.Count == 0 && prefixes.Count == 0 && this.prefix.Length != 0)
        throw new DirectoryNotFoundException(this.GetLocation());

      return objects
        .Where(o => o.Key != this.prefix)
        .Select(o => new FileProxy(this.s3Client, this.bucketName, this.rootPath, this.RelativePath, o.Key[this.prefix.Length..], o.Size ?? 0) as IFileProxy)
        .ToList();
    }

    catch (Exception e) when (e is not FileStorageException and not OperationCanceledException)
    {
      throw this.Exception(e);
    }
  }

  // Normalizes a relative path to the form of the keys: "/" separators, no leading or trailing ones.
  internal static string Normalize(string? path)
  {
    return PathNormalizer.Normalize(path ?? string.Empty).Replace(Path.DirectorySeparatorChar, '/');
  }

  private string GetLocation()
  {
    return $"s3://{this.bucketName}/{this.prefix}";
  }

  // Lists the objects of the directory: all of them (with the ones of the subdirectories), or only its own ones with
  // the prefixes of the subdirectories (e.g. "products/shoes/"). They are listed before they are changed, as the
  // listing is paged.
  private async Task<(List<S3Object> Objects, List<string> Prefixes)> ListAsync(bool recursive, CancellationToken cancellationToken)
  {
    List<S3Object> objects = [];
    List<string> prefixes = [];
    ListObjectsV2Request request = new ListObjectsV2Request { BucketName = this.bucketName, Prefix = this.prefix, Delimiter = recursive ? null : "/" };
    ListObjectsV2Response response;

    do
    {
      response = await this.s3Client.ListObjectsV2Async(request, cancellationToken);
      objects.AddRange(response.S3Objects ?? []);
      prefixes.AddRange(response.CommonPrefixes ?? []);
      request.ContinuationToken = response.NextContinuationToken;
    }
    while (response.IsTruncated == true);

    return (objects, prefixes);
  }

  private ParallelOptions GetParallelOptions(CancellationToken cancellationToken)
  {
    return new ParallelOptions { MaxDegreeOfParallelism = MaxDegreeOfParallelism, CancellationToken = cancellationToken };
  }

  // Deletes the copies after a failed move, ignoring the errors, as it's done while handling another error.
  private async Task TryDeleteObjectsAsync(IEnumerable<string> keys)
  {
    try
    {
      await this.DeleteObjectsAsync(keys, CancellationToken.None);
    }

    catch (Exception)
    {
    }
  }

  private async Task DeleteObjectsAsync(IEnumerable<string> keys, CancellationToken cancellationToken)
  {
    await Parallel.ForEachAsync(keys, this.GetParallelOptions(cancellationToken), async (k, ct) => {
      await this.s3Client.DeleteObjectAsync(this.bucketName, k, ct);
    });
  }

  // Wraps an error of the service into the matching file storage exception.
  private FileStorageException Exception(Exception e)
  {
    switch (e)
    {
      case AmazonServiceException { StatusCode: HttpStatusCode.Forbidden }:
        return new AccessDeniedException(this.GetLocation(), e);
      default:
        return new FileStorageException(this.GetLocation(), e);
    }
  }
}
