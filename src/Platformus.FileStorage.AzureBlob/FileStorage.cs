// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.FileStorage.AzureBlob;

/// <summary>
/// File storage in a container of Azure Blob Storage, set by <see cref="FileStorageOptions.Origin"/>,
/// <see cref="FileStorageOptions.Identifier"/>, <see cref="FileStorageOptions.Secret"/>, and
/// <see cref="FileStorageOptions.RootPath"/>, which starts with the name of the container (e.g. "files" or
/// "files/platformus"). The files are stored as the blobs with the names made from their paths (e.g.
/// "products/red-sneakers.jpg"), under the prefix set by the rest of the root path if there is any.
/// The container has no directories (the account is expected to have the flat namespace): a directory exists while
/// there are blobs with its prefix (see <see cref="DirectoryProxy"/>).
/// </summary>
public class FileStorage : IFileStorage
{
  private readonly BlobContainerClient containerClient;
  private readonly string rootPath;

  /// <summary>
  /// Creates the storage.
  /// Without <see cref="FileStorageOptions.Secret"/>, the credentials of the environment are used
  /// (<see cref="DefaultAzureCredential"/>, e.g. a managed identity or the account of the Azure CLI).
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// The root path, or both the address and the name of the account, aren't set.
  /// </exception>
  /// <exception cref="InvalidPathException">The root path contains ".." segments.</exception>
  public FileStorage(IOptions<FileStorageOptions> options)
  {
    FileStorageOptions fileStorageOptions = options.Value;
    string[] rootPathSegments = DirectoryProxy.Normalize(fileStorageOptions.RootPath).Split('/', StringSplitOptions.RemoveEmptyEntries);

    if (rootPathSegments.Length == 0)
      throw new InvalidOperationException($"{FileStorageOptions.SectionName}:{nameof(FileStorageOptions.RootPath)} must start with the name of the container.");

    if (string.IsNullOrWhiteSpace(fileStorageOptions.Origin) && string.IsNullOrWhiteSpace(fileStorageOptions.Identifier))
      throw new InvalidOperationException($"{FileStorageOptions.SectionName}:{nameof(FileStorageOptions.Origin)} or {FileStorageOptions.SectionName}:{nameof(FileStorageOptions.Identifier)} must be set to the address or the name of the account.");

    Uri serviceUri = new Uri(string.IsNullOrWhiteSpace(fileStorageOptions.Origin) ? $"https://{fileStorageOptions.Identifier}.blob.core.windows.net" : fileStorageOptions.Origin);
    BlobServiceClient serviceClient;

    if (string.IsNullOrWhiteSpace(fileStorageOptions.Secret))
      serviceClient = new BlobServiceClient(serviceUri, new DefaultAzureCredential());

    else
    {
      // The account name is the first segment of the host (e.g. "account.blob.core.windows.net") or of the path of
      // the emulator (e.g. "http://127.0.0.1:10000/devstoreaccount1"), if it isn't set.
      string accountName = string.IsNullOrWhiteSpace(fileStorageOptions.Identifier)
        ? new BlobUriBuilder(serviceUri).AccountName
        : fileStorageOptions.Identifier;

      serviceClient = new BlobServiceClient(serviceUri, new StorageSharedKeyCredential(accountName, fileStorageOptions.Secret));
    }

    this.containerClient = serviceClient.GetBlobContainerClient(rootPathSegments[0]);
    this.rootPath = string.Join('/', rootPathSegments.Skip(1));
  }

  /// <inheritdoc/>
  public IDirectoryProxy CreateDirectoryProxy(string relativePath)
  {
    return new DirectoryProxy(this.containerClient, this.rootPath, relativePath);
  }

  /// <inheritdoc/>
  public IFileProxy CreateFileProxy(string relativePath, string filename)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(filename);
    return new FileProxy(this.containerClient, this.rootPath, relativePath, filename);
  }
}
