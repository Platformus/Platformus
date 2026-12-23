// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using Microsoft.EntityFrameworkCore;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The sitemap, the RSS feeds, and the output caching of the site.
/// </summary>
public class WebsiteFeedTests : IntegrationTest<WebsiteFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteFeedTests(WebsiteFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Sitemap_HasPublishedPagesAndPagesOfApp()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string pageUrl = $"/tours/venus-{Guid.NewGuid():N}";
    string draftUrl = $"/tours/pluto-{Guid.NewGuid():N}";
    string bannerUrl = $"/banners/mars-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Venus: bring a fan" }, url = pageUrl, isPublished = true }, culture: "*");
    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Pluto: coming soon" }, url = draftUrl }, culture: "*");
    await content.CreateObjectAsync(this.Factory.Banner, new { title = new { en = "Mars: 50% off" }, url = bannerUrl, isPublished = true }, culture: "*");

    HttpResponseMessage response = await this.Anonymous.GetAsync("/sitemap.xml");
    string xml = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
    Assert.Contains($"<loc>http://localhost{pageUrl}</loc><lastmod>", xml);
    Assert.Contains("<loc>http://localhost/search</loc>", xml);
    Assert.DoesNotContain(draftUrl, xml);
    Assert.DoesNotContain(bannerUrl, xml);
  }

  [Fact]
  public async Task Rss_HasNewestPublishedObjectsOfClass()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string firstUrl = $"/tours/moon-{Guid.NewGuid():N}";
    string secondUrl = $"/tours/mars-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "The Moon: a weekend trip" }, url = firstUrl, isPublished = true }, culture: "*");
    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Mars: a summer camp" }, url = secondUrl, isPublished = true }, culture: "*");

    HttpResponseMessage response = await this.Anonymous.GetAsync("/tours/rss.xml");
    string xml = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    Assert.Equal("application/rss+xml", response.Content.Headers.ContentType?.MediaType);
    Assert.Contains("<title>Space tours</title>", xml);
    Assert.Contains($"<item><title>Mars: a summer camp</title><link>http://localhost{secondUrl}</link>", xml);

    // The newest ones first.
    Assert.True(xml.IndexOf(secondUrl, StringComparison.Ordinal) < xml.IndexOf(firstUrl, StringComparison.Ordinal));
  }

  [Fact]
  public async Task Page_IsCachedAndEvictedOnChange()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string url = $"/tours/saturn-{Guid.NewGuid():N}";
    int id = (await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Saturn: rings included" }, url, isPublished = true }, culture: "*"))["id"]!.GetValue<int>();

    Assert.Contains("Saturn: rings included", await this.GetHtmlAsync(url));

    // A change made directly in the database (without the events) isn't seen while the page is cached.
    await this.Factory.WithDbAsync(db => db.Set<Platformus.Content.Data.Entities.LocalizedProperty>()
      .Where(lp => lp.Property!.ObjectId == id)
      .ExecuteUpdateAsync(s => s.SetProperty(lp => lp.StringValue, "Saturn: rings sold out"), TestContext.Current.CancellationToken));

    Assert.Contains("Saturn: rings included", await this.GetHtmlAsync(url));

    // A change of the content evicts the cached pages.
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsync($"{this.Factory.Page.Url}/{id}?culture=en", new[] { new { op = "replace", path = "/title", value = "Saturn: now with more rings" } })).StatusCode);

    Assert.Contains("Saturn: now with more rings", await this.GetHtmlAsync(url));
  }

  private async Task<string> GetHtmlAsync(string url)
  {
    return await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
  }
}
