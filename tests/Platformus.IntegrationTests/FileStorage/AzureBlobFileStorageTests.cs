// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Azure.Storage;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.IntegrationTests.FileStorage;

/// <summary>
/// The Azure Blob Storage storage, set by the environment variables with the "PLATFORMUS_TESTS_AZUREBLOB_" prefix and
/// the names of the options (e.g. "PLATFORMUS_TESTS_AZUREBLOB_Origin" is "http://127.0.0.1:10000/devstoreaccount1" of
/// Azurite). The tests are skipped without "PLATFORMUS_TESTS_AZUREBLOB_RootPath" (the name of the container), the
/// container is created if it doesn't exist.
/// </summary>
public class AzureBlobFileStorageTests : FileStorageTests
{
  protected override bool KeepsEmptyDirectories => false;

  protected override IFileStorage CreateFileStorage(string rootPath)
  {
    FileStorageOptions options = new ConfigurationBuilder().AddEnvironmentVariables("PLATFORMUS_TESTS_AZUREBLOB_").Build().Get<FileStorageOptions>() ?? new FileStorageOptions();

    Assert.SkipWhen(string.IsNullOrWhiteSpace(options.RootPath), "The Azure Blob Storage storage isn't configured (PLATFORMUS_TESTS_AZUREBLOB_RootPath).");

    // The container is created with the account key, as the tests run on an emulator or a test account.
    BlobServiceClient serviceClient = new BlobServiceClient(new Uri(options.Origin ?? $"https://{options.Identifier}.blob.core.windows.net"), new StorageSharedKeyCredential(options.Identifier, options.Secret));

    serviceClient.GetBlobContainerClient(options.RootPath).CreateIfNotExists();
    options.RootPath = $"{options.RootPath}/{rootPath}";
    return new Platformus.FileStorage.AzureBlob.FileStorage(Options.Create(options));
  }
}
