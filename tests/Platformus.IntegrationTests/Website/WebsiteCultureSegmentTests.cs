// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.RegularExpressions;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The pages of the site with the cultures in the URLs: "/uk/about" is the object with the URL "/about" in Ukrainian.
/// </summary>
public class WebsiteCultureSegmentTests : IntegrationTest<WebsiteCultureSegmentFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteCultureSegmentTests(WebsiteCultureSegmentFactory factory) : base(factory)
  {
  }

  [Theory]
  [InlineData("en", "Jupiter: the grand tour")]
  [InlineData("uk", "Юпітер: великий тур")]
  public async Task Get_UrlWithCulture_ShowsObjectInCulture(string cultureId, string expectedTitle)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/tours/jupiter-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Jupiter: the grand tour", uk = "Юпітер: великий тур" }, url, isPublished = true }, culture: "*");

    string html = await (await this.Anonymous.GetAsync($"/{cultureId}{url}")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    Assert.Contains($"<h1>{expectedTitle}</h1>", html);
    Assert.Contains($"<p class=\"culture\">{cultureId}</p>", html);
  }

  [Fact]
  public async Task Get_CultureRoot_ShowsObjectWithRootUrl()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Welcome aboard", uk = "Ласкаво просимо на борт" }, url = "/", isPublished = true }, culture: "*");

    Assert.Contains("<h1>Ласкаво просимо на борт</h1>", await (await this.Anonymous.GetAsync("/uk")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Menu_UrlsAndNames_AreInCultureOfPage()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Mars: pack light", uk = "Марс: беріть мінімум речей" }, url = "/tours/mars", isPublished = true }, culture: "*");

    string html = await this.GetHtmlAsync("/uk/tours/mars");

    Assert.Contains("href=\"/uk/tours/mars\">Марс</a>", html);
    Assert.Contains("href=\"/uk/contacts\">Контакти</a>", html);
    Assert.Contains("<a class=\"menu__item-name-level-2 menu__item-name--active-level-2\" href=\"/uk/tours/mars\">", html);
  }

  [Fact]
  public async Task Sitemap_HasPagesInEachCulture()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/tours/venus-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Venus: bring a fan", uk = "Венера: візьміть вентилятор" }, url, isPublished = true }, culture: "*");

    string xml = await (await this.Anonymous.GetAsync("/sitemap.xml")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    Assert.Contains($"<loc>http://localhost/en{url}</loc>", xml);
    Assert.Contains($"<loc>http://localhost/uk{url}</loc>", xml);
  }

  [Fact]
  public async Task SubmitForm_WithRedirectUrl_RedirectsToItInCultureOfPage()
  {
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent("Callback"), "_form" },
      { new StringContent("/uk/contacts"), "_origin" },
      { new StringContent(Unique("+380")), "Phone" }
    };

    HttpResponseMessage response = await this.Anonymous.SendAsync(HttpMethod.Post, "/form-submissions", form);

    Assert.Equal("/uk/thank-you", response.Headers.Location?.OriginalString);
  }

  [Fact]
  public async Task SubmitForm_FromPageWithoutSupportedCulture_RedirectsWithoutCulture()
  {
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent("Callback"), "_form" },
      { new StringContent("/kl/contacts"), "_origin" },
      { new StringContent(Unique("+380")), "Phone" }
    };

    HttpResponseMessage response = await this.Anonymous.SendAsync(HttpMethod.Post, "/form-submissions", form);

    Assert.Equal("/thank-you", response.Headers.Location?.OriginalString);
  }

  [Fact]
  public async Task Get_Root_RedirectsToCurrentCulture()
  {
    HttpResponseMessage response = await this.Anonymous.GetAsync("/");

    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    Assert.Equal("/en", response.Headers.Location?.OriginalString);
  }

  [Fact]
  public async Task Get_Root_KeepsQueryString()
  {
    HttpResponseMessage response = await this.Anonymous.GetAsync("/?utm_source=test");

    Assert.Equal("/en?utm_source=test", response.Headers.Location?.OriginalString);
  }

  [Theory]
  [InlineData("/en/", "/en")]
  [InlineData("/en/about/?page=2", "/en/about?page=2")]
  [InlineData("/EN/about", "/en/about")]
  [InlineData("/Uk/", "/uk")]
  public async Task Get_NotOnlyFormOfUrl_RedirectsPermanentlyToIt(string url, string expectedUrl)
  {
    HttpResponseMessage response = await this.Anonymous.GetAsync(url);

    Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
    Assert.Equal(expectedUrl, response.Headers.Location?.OriginalString);
  }

  [Theory]
  [InlineData("/fr/about")]
  [InlineData("/about")]
  public async Task Get_UnknownCulture_Returns404(string url)
  {
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  // Returns the HTML of the page without the whitespace between the tags, so it doesn't depend on the line endings of
  // the views.
  private async Task<string> GetHtmlAsync(string url)
  {
    string html = await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    return Regex.Replace(html, @">\s+<", "><");
  }
}
