// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Amazon.S3;
using Amazon.S3.Util;
using Amazon.Util;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.IntegrationTests.FileStorage;

/// <summary>
/// The S3 storage, set by the environment variables with the "PLATFORMUS_TESTS_S3_" prefix and the names of the
/// options (e.g. "PLATFORMUS_TESTS_S3_Origin" is "http://localhost:9000" of MinIO). The tests are skipped without
/// "PLATFORMUS_TESTS_S3_RootPath" (the name of the bucket), the bucket is created if it doesn't exist.
/// </summary>
public class S3FileStorageTests : FileStorageTests
{
  private Platformus.FileStorage.S3.FileStorage? s3FileStorage;

  protected override bool KeepsEmptyDirectories => false;

  public override async ValueTask DisposeAsync()
  {
    await base.DisposeAsync();
    this.s3FileStorage?.Dispose();
  }

  protected override IFileStorage CreateFileStorage(string rootPath)
  {
    FileStorageOptions options = new ConfigurationBuilder().AddEnvironmentVariables("PLATFORMUS_TESTS_S3_").Build().Get<FileStorageOptions>() ?? new FileStorageOptions();

    Assert.SkipWhen(string.IsNullOrWhiteSpace(options.RootPath), "The S3 storage isn't configured (PLATFORMUS_TESTS_S3_RootPath).");
    EnsureBucketAsync(options, options.RootPath!).GetAwaiter().GetResult();
    options.RootPath = $"{options.RootPath}/{rootPath}";
    this.s3FileStorage = new Platformus.FileStorage.S3.FileStorage(Options.Create(options));
    return this.s3FileStorage;
  }

  private static async Task EnsureBucketAsync(FileStorageOptions options, string bucketName)
  {
    AmazonS3Config config = new AmazonS3Config { ServiceURL = options.Origin, AuthenticationRegion = AWSSDKUtils.DetermineRegion(options.Origin), ForcePathStyle = true };

    using AmazonS3Client s3Client = new AmazonS3Client(options.Identifier, options.Secret, config);

    if (!await AmazonS3Util.DoesS3BucketExistV2Async(s3Client, bucketName))
      await s3Client.PutBucketAsync(bucketName);
  }
}
