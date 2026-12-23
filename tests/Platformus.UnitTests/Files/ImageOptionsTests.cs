// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Files;

namespace Platformus.UnitTests.Files;

/// <summary>
/// The preset sizes of the processed images.
/// </summary>
public class ImageOptionsTests
{
  [Theory]
  [InlineData("w480")]
  [InlineData("h600")]
  [InlineData("w480-h360")]
  [InlineData("w400-h400-contain")]
  [InlineData("w400-h400-cover")]
  [InlineData("w4000")]
  public void AreSizesValid_ValidSize_ReturnsTrue(string size)
  {
    Assert.True(new ImageOptions { Sizes = [size] }.AreSizesValid());
  }

  [Theory]
  [InlineData("")]
  [InlineData("480")]
  [InlineData("W480")]
  [InlineData("w0")]
  [InlineData("w-480")]
  [InlineData("w4001")]
  [InlineData("h360-w480")]
  [InlineData("w480-contain")]
  [InlineData("w480-h360-fill")]
  [InlineData("w480-h360-contain-cover")]
  public void AreSizesValid_InvalidSize_ReturnsFalse(string size)
  {
    Assert.False(new ImageOptions { Sizes = [size] }.AreSizesValid());
  }
}
