// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.UnitTests.FileStorage;

/// <summary>
/// The names of the uploaded files.
/// </summary>
public class FilenameNormalizerTests
{
  [Theory]
  [InlineData("moon.jpg", "moon.jpg")]
  [InlineData("Full Moon.JPG", "full-moon.jpg")]
  [InlineData("earth - moon.txt", "earth-moon.txt")]
  [InlineData("Повний Місяць.png", "повний-місяць.png")]
  [InlineData("are#we%there?.txt", "are-we-there.txt")]
  [InlineData(".htaccess", "htaccess")]
  [InlineData("../../etc/passwd", "passwd")]
  [InlineData("C:\\Users\\astronaut\\flight-plan.pdf", "flight-plan.pdf")]
  [InlineData("cv\u202Efdp.exe", "cvfdp.exe")]
  [InlineData("pass\u200Bport\uFEFF.pdf", "passport.pdf")]
  [InlineData("logo\uE000.png", "logo.png")]
  [InlineData("rocket \U0001F680.png", "rocket-\U0001F680.png")]
  [InlineData("broken\uD800.txt", "broken.txt")]
  [InlineData("   ", "")]
  [InlineData(null, "")]
  public void Normalize_ReturnsSafeLowercaseName(string? name, string expected)
  {
    Assert.Equal(expected, FilenameNormalizer.Normalize(name));
  }

  [Fact]
  public void Normalize_LongName_IsShortenedKeepingExtension()
  {
    string normalizedName = FilenameNormalizer.Normalize(string.Concat(Enumerable.Repeat("far-far-away-", 25)) + ".pdf");

    Assert.Equal(FilenameNormalizer.MaxLength, normalizedName.Length);
    Assert.EndsWith(".pdf", normalizedName);
  }
}
