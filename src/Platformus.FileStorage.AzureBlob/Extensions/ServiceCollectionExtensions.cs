// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;

namespace Platformus.FileStorage.AzureBlob.Extensions;

/// <summary>
/// Registration of the Azure Blob Storage file storage.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers the file storage (<see cref="IFileStorage"/>) in a container of Azure Blob Storage, set by the
  /// "FileStorage" configuration section (see <see cref="FileStorage"/>). It's created once, as its client is shared by
  /// the requests. It replaces the file system storage (it's the one by default), so it can be called before or after
  /// <c>AddPlatformus</c>.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public static void AddPlatformusAzureBlobFileStorage(this IServiceCollection services)
  {
    services.Replace(ServiceDescriptor.Singleton<IFileStorage, FileStorage>());
  }
}
