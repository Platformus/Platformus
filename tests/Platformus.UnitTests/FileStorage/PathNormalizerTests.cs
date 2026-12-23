// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage.FileSystem;

namespace Platformus.UnitTests.FileStorage;

/// <summary>
/// The paths of the file system storage.
/// </summary>
public class PathNormalizerTests
{
  private static readonly string RootPath = PathNormalizer.GetRootPath(Path.Combine(Path.GetTempPath(), "platformus-root"));

  [Theory]
  [InlineData("planets/mars", new[] { "planets", "mars" })]
  [InlineData("planets/./mars", new[] { "planets", "mars" })]
  [InlineData("planets//mars", new[] { "planets", "mars" })]
  [InlineData("planets\\mars", new[] { "planets", "mars" })]
  [InlineData("/planets/mars/", new[] { "planets", "mars" })]
  [InlineData("./planets", new[] { "planets" })]
  public void Normalize_ValidPath_ReturnsSegmentsJoined(string path, string[] segments)
  {
    Assert.Equal(Path.Combine(segments), PathNormalizer.Normalize(path));
  }

  [Theory]
  [InlineData("..")]
  [InlineData("../planets")]
  [InlineData("planets/../../mars")]
  [InlineData("planets\\..\\mars")]
  [InlineData("planets/./../mars")]
  public void Normalize_ParentSegments_Throws(string path)
  {
    Assert.Throws<InvalidPathException>(() => PathNormalizer.Normalize(path));
  }

  [Fact]
  public void Combine_PathInsideRoot_ReturnsFullPath()
  {
    Assert.Equal(Path.Combine(RootPath, "planets", "mars.txt"), PathNormalizer.Combine(RootPath, "planets", "mars.txt"));
    Assert.Equal(RootPath, PathNormalizer.Combine(RootPath, string.Empty));
  }

  [Theory]
  [InlineData("..")]
  [InlineData("../platformus-root-evil/file.txt")]
  [InlineData("planets/../../file.txt")]
  public void Combine_PathOutsideRoot_Throws(string path)
  {
    Assert.Throws<InvalidPathException>(() => PathNormalizer.Combine(RootPath, path));
  }

  [Fact]
  public void Combine_AbsolutePath_Throws()
  {
    // Path.Combine drops the root before an absolute path, so the result must be checked.
    Assert.Throws<InvalidPathException>(() => PathNormalizer.Combine(RootPath, Path.Combine(Path.GetTempPath(), "other", "file.txt")));
  }

  [Theory]
  [InlineData(".")]
  [InlineData("..")]
  [InlineData("planets/mars")]
  [InlineData("planets\\mars")]
  [InlineData("mars\0moon")]
  public void ValidateFilename_InvalidName_Throws(string filename)
  {
    Assert.Throws<InvalidPathException>(() => PathNormalizer.ValidateFilename(filename));
  }

  [Theory]
  [InlineData("mars.txt")]
  [InlineData(".hidden")]
  [InlineData("місяць.jpg")]
  public void ValidateFilename_ValidName_DoesNotThrow(string filename)
  {
    PathNormalizer.ValidateFilename(filename);
  }
}
