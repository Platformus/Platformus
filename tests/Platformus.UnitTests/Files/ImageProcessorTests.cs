// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Shared;
using Platformus.Files;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Platformus.UnitTests.Files;

/// <summary>
/// The image processing and the types of the images that can be resized.
/// </summary>
public class ImageProcessorTests
{
  [Theory]
  [InlineData("image/jpeg", true)]
  [InlineData("image/PNG", true)]
  [InlineData("image/webp", true)]
  [InlineData("image/gif", false)]
  [InlineData("image/svg+xml", false)]
  [InlineData("application/pdf", false)]
  [InlineData(null, false)]
  public void IsResizable_ByContentType(string? contentType, bool isResizable)
  {
    Assert.Equal(isResizable, ImageTypes.IsResizable(contentType));
  }

  [Theory]
  [InlineData("https://example.com/files/k3f9x2qa/photo.JPG?w=300", true)]
  [InlineData("photo.webp", true)]
  [InlineData("logo.svg", false)]
  [InlineData("https://example.com/files/k3f9x2qa/spinner.gif?token=a.jpg", false)]
  public void IsResizable_ByName(string filename, bool isResizable)
  {
    Assert.Equal(isResizable, ImageTypes.IsResizableByName(filename));
  }

  // All the frames of an animated image are loaded, so they are counted in the limit of the pixels.
  [Theory]
  [InlineData(1, true)]
  [InlineData(3, false)]
  public async Task Process_LargerThanMaxPixelsWithFrames_IsNotProcessed(int frameCount, bool isProcessed)
  {
    using MemoryStream input = new MemoryStream();

    using (Image<Rgba32> image = new Image<Rgba32>(10, 10))
    {
      for (int i = 1; i < frameCount; i++)
        image.Frames.AddFrame(image.Frames.RootFrame);

      await image.SaveAsGifAsync(input, TestContext.Current.CancellationToken);
    }

    input.Position = 0;

    ImageSharpImageProcessor processor = new ImageSharpImageProcessor(Options.Create(new ImageOptions { MaxPixels = 250 }));
    MemoryStream? output = await processor.ProcessAsync(input, new ImageRequest(5, null, ImageFit.Contain, null), TestContext.Current.CancellationToken);

    Assert.Equal(isProcessed, output != null);
  }
}
