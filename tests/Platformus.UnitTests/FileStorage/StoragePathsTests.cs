// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.UnitTests.FileStorage;

/// <summary>
/// The paths of the content of the files in the storage.
/// </summary>
public class StoragePathsTests
{
  [Fact]
  public void CreateFilepath_HasDateIdAndName()
  {
    Assert.Equal("2026/12/03/k3f9x2qa-red-sneakers.jpg", StoragePaths.CreateFilepath("k3f9x2qa", "red-sneakers.jpg", new DateTime(2026, 12, 3, 23, 59, 0, DateTimeKind.Utc)));
  }
}
