// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Shared;

namespace Platformus.UnitTests.FileStorage;

/// <summary>
/// The IDs and the URLs of the files.
/// </summary>
public class FileUrlBuilderTests
{
  [Fact]
  public void FileIds_AreShortRandomAndValid()
  {
    string id = FileIds.Create();

    Assert.Matches("^[a-z0-9]{8}$", id);
    Assert.True(FileIds.IsValid(id));
    Assert.NotEqual(id, FileIds.Create());
    Assert.False(FileIds.IsValid("K3F9X2QA"));
    Assert.False(FileIds.IsValid("k3f9x2q"));
    Assert.False(FileIds.IsValid(null));
  }

  [Theory]
  [InlineData("https://example.com/files", "/files")]
  [InlineData("https://example.com/files/", "/files")]
  [InlineData("https://files.example.com", "/")]
  public void GetUrl_IsByIdAndEscapedName(string baseUrl, string basePath)
  {
    FileUrlBuilder fileUrlBuilder = Create(baseUrl);
    string url = fileUrlBuilder.GetUrl("k3f9x2qa", "red sneakers.jpg");

    Assert.Equal($"{baseUrl.TrimEnd('/')}/k3f9x2qa/red%20sneakers.jpg", url);
    Assert.Equal(basePath, fileUrlBuilder.BasePath);
    Assert.Equal($"{baseUrl.TrimEnd('/')}/k3f9x2qa/cv.pdf?token=a%2Bb", fileUrlBuilder.GetUrl("k3f9x2qa", "cv.pdf", "a+b"));
  }

  private static FileUrlBuilder Create(string baseUrl)
  {
    return new FileUrlBuilder(Options.Create(new FileStorageOptions { BaseUrl = baseUrl }));
  }
}
