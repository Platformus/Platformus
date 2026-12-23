// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.RegularExpressions;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The images of the site: rendered with the resized versions, so the browser loads the one it needs.
/// </summary>
public class WebsiteImageTests : IntegrationTest<WebsiteFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteImageTests(WebsiteFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Image_WithoutSize_HasResizedVersionsToChooseFrom()
  {
    string img = await this.GetImageTagAsync("orbit.png", "page__image");
    // The URLs have the version of the image (so it's cached for long) and the signature of the size.
    Assert.Matches($"src=\"{ImageUrlPattern("orbit", "w=960")}\"", img);
    Assert.Matches($"srcset=\"{ImageUrlPattern("orbit", "w=480")} 480w, {ImageUrlPattern("orbit", "w=960")} 960w, {ImageUrlPattern("orbit", "w=1440")} 1440w, {ImageUrlPattern("orbit", "w=1920")} 1920w\"", img);
    Assert.Contains("sizes=\"100vw\"", img);
    Assert.Contains("loading=\"lazy\"", img);
    Assert.Contains("decoding=\"async\"", img);
  }

  [Fact]
  public async Task Image_WithSize_IsCutToItAndDoubledForHighDensityScreens()
  {
    string img = await this.GetImageTagAsync("crew.png", "alt=\"Preview\"");

    Assert.Matches($"src=\"{ImageUrlPattern("crew", "w=300&amp;h=200")}\"", img);
    Assert.Matches($"srcset=\"{ImageUrlPattern("crew", "w=600&amp;h=400")} 2x\"", img);

    // Any size is delivered by the signed URL, not only the preset ones.
    string src = Regex.Match(img, "src=\"(?<url>[^\"]+)\"").Groups["url"].Value.Replace("&amp;", "&");

    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(src)).StatusCode);
    Assert.Contains("width=\"300\" height=\"200\"", img);
  }

  // The invalid widths of the "image-widths" attribute are skipped, so it has the default ones if there are no others.
  [Fact]
  public async Task Image_InvalidWidths_HasDefaultOnes()
  {
    string img = await this.GetImageTagAsync("moon.png", "alt=\"Invalid widths\"");

    Assert.Matches($"srcset=\"{ImageUrlPattern("moon", "w=480")} 480w, ", img);
  }

  [Fact]
  public async Task Image_NotSet_IsNotRendered()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/tours/no-photos-{Guid.NewGuid():N}";

    // The photos of the dark side of the Moon are classified.
    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "The dark side of the Moon" }, url, isPublished = true }, culture: "*");

    Assert.DoesNotContain("<img", await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  // The pattern of the URL of the processed image with the signature of the processing.
  private static string ImageUrlPattern(string name, string processing)
  {
    return $"http://localhost/files/[a-z0-9]{{8}}/{name}\\.png\\?{processing}&amp;s=[A-Za-z0-9_-]{{22}}";
  }

  // Creates a published page with the uploaded image and returns the "img" tag of its HTML that has the text.
  private async Task<string> GetImageTagAsync(string filename, string text)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string imageId = (await content.UploadFileAsync(filename, ContentBuilder.Png))["id"]!.GetValue<string>();
    string url = $"/tours/photos-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Photos from the orbit" }, url, image = imageId, isPublished = true }, culture: "*");

    string html = await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    return Regex.Matches(html, "<img [^>]+>").Select(m => m.Value).Single(img => img.Contains(text, StringComparison.Ordinal));
  }
}
