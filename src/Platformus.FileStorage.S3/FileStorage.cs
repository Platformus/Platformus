// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.Util;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.FileStorage.S3;

/// <summary>
/// File storage in a bucket of Amazon S3 or a compatible service (e.g. MinIO or Cloudflare R2), set by
/// <see cref="FileStorageOptions.Origin"/>, <see cref="FileStorageOptions.Identifier"/>,
/// <see cref="FileStorageOptions.Secret"/>, and <see cref="FileStorageOptions.RootPath"/>, which starts with the name
/// of the bucket (e.g. "files" or "files/platformus"). The files are stored as the objects with the keys made from
/// their paths (e.g. "products/red-sneakers.jpg"), under the prefix set by the rest of the root path if there is any.
/// The bucket has no directories: a directory exists while there are objects with its prefix (see
/// <see cref="DirectoryProxy"/>).
/// </summary>
public class FileStorage : IFileStorage, IDisposable
{
  private readonly AmazonS3Client s3Client;
  private readonly string bucketName;
  private readonly string rootPath;

  /// <summary>
  /// Creates the storage.
  /// Without <see cref="FileStorageOptions.Identifier"/> and <see cref="FileStorageOptions.Secret"/>, the credentials
  /// of the environment are used (e.g. an IAM role or the "AWS_ACCESS_KEY_ID" and "AWS_SECRET_ACCESS_KEY" variables).
  /// </summary>
  /// <exception cref="InvalidOperationException">The root path isn't set.</exception>
  /// <exception cref="InvalidPathException">The root path contains ".." segments.</exception>
  public FileStorage(IOptions<FileStorageOptions> options)
  {
    FileStorageOptions fileStorageOptions = options.Value;
    string[] rootPathSegments = DirectoryProxy.Normalize(fileStorageOptions.RootPath).Split('/', StringSplitOptions.RemoveEmptyEntries);

    if (rootPathSegments.Length == 0)
      throw new InvalidOperationException($"{FileStorageOptions.SectionName}:{nameof(FileStorageOptions.RootPath)} must start with the name of the bucket.");

    AmazonS3Config config = new AmazonS3Config();

    // The address of Amazon S3 only sets the region (e.g. "eu-central-1" of "https://s3.eu-central-1.amazonaws.com").
    if (!string.IsNullOrWhiteSpace(fileStorageOptions.Origin) && new Uri(fileStorageOptions.Origin).Host.Contains(".amazonaws.com", StringComparison.OrdinalIgnoreCase))
      config.RegionEndpoint = RegionEndpoint.GetBySystemName(AWSSDKUtils.DetermineRegion(fileStorageOptions.Origin));

    // A compatible service is addressed by the path (e.g. "http://localhost:9000/bucket/key"), as it may have no DNS
    // names of the buckets, and the checksums are sent only when they are required, as not all the services support
    // the default ones of the SDK. The requests are signed with the region of the address (e.g. "eu-central-1" of
    // "https://s3.eu-central-1.wasabisys.com"), or with "us-east-1" if it has none (e.g. MinIO or Cloudflare R2).
    else if (!string.IsNullOrWhiteSpace(fileStorageOptions.Origin))
    {
      config.ServiceURL = fileStorageOptions.Origin;
      config.ForcePathStyle = true;
      config.AuthenticationRegion = AWSSDKUtils.DetermineRegion(fileStorageOptions.Origin);
      config.RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED;
      config.ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED;
    }

    this.s3Client = string.IsNullOrWhiteSpace(fileStorageOptions.Identifier) || string.IsNullOrWhiteSpace(fileStorageOptions.Secret)
      ? new AmazonS3Client(config)
      : new AmazonS3Client(new BasicAWSCredentials(fileStorageOptions.Identifier, fileStorageOptions.Secret), config);

    this.bucketName = rootPathSegments[0];
    this.rootPath = string.Join('/', rootPathSegments.Skip(1));
  }

  /// <inheritdoc/>
  public IDirectoryProxy CreateDirectoryProxy(string relativePath)
  {
    return new DirectoryProxy(this.s3Client, this.bucketName, this.rootPath, relativePath);
  }

  /// <inheritdoc/>
  public IFileProxy CreateFileProxy(string relativePath, string filename)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    return new FileProxy(this.s3Client, this.bucketName, this.rootPath, relativePath, filename);
  }

  /// <summary>
  /// Disposes the S3 client.
  /// </summary>
  public void Dispose()
  {
    this.Dispose(true);
    GC.SuppressFinalize(this);
  }

  /// <summary>
  /// Disposes the S3 client.
  /// </summary>
  /// <param name="disposing">Whether it's called by <see cref="Dispose()"/>.</param>
  protected virtual void Dispose(bool disposing)
  {
    if (disposing)
      this.s3Client.Dispose();
  }
}
