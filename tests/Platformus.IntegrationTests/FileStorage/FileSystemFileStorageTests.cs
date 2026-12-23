// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.IntegrationTests.FileStorage;

/// <summary>
/// The file system storage in the temporary folder.
/// </summary>
public class FileSystemFileStorageTests : FileStorageTests
{
  protected override IFileStorage CreateFileStorage(string rootPath)
  {
    return new Core.Domain.Services.FileStorage.FileSystem.FileStorage(Options.Create(new FileStorageOptions { RootPath = Path.Combine(Path.GetTempPath(), rootPath) }));
  }
}
