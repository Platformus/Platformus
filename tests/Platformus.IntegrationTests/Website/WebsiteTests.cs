// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.RegularExpressions;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The pages of the site: the published objects with the URLs, shown with the templates of their classes.
/// </summary>
public class WebsiteTests : IntegrationTest<WebsiteFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteTests(WebsiteFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Get_PublishedObject_IsShownWithTemplateOfClass()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/tours/mars-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Mars for beginners", uk = "Марс для початківців" }, url, isPublished = true }, culture: "*");

    HttpResponseMessage response = await this.Anonymous.GetAsync(url);

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Contains("<h1>Mars for beginners</h1>", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Get_ObjectOfClassWithTemplateInOptions_IsShownWithIt()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/deals/moon-{Guid.NewGuid():N}";

    await content.CreateObjectAsync(this.Factory.Landing, new { title = new { en = "Two tickets to the Moon for the price of one" }, url, isPublished = true }, culture: "*");

    Assert.Contains("<h1 class=\"promo\">Two tickets to the Moon for the price of one</h1>", await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Get_TemplateWithModelType_GetsObjectAsIt()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string imageId = (await content.UploadFileAsync("moon.png", ContentBuilder.Png))["id"]!.GetValue<string>();
    string url = $"/deals/moon-{Guid.NewGuid():N}";
    int id = (await content.CreateObjectAsync(this.Factory.Landing, new { title = new { en = "The Moon: a weekend for two" }, url, image = imageId, isPublished = true }, culture: "*"))["id"]!.GetValue<int>();
    string html = await this.GetHtmlAsync(url);

    Assert.Contains("<h1 class=\"promo\">The Moon: a weekend for two</h1>", html);
    Assert.Contains($"<p class=\"promo__info\">Landing #{id}</p>", html);

    // The image of the object as the model type is rendered the same way as the one of its values.
    Assert.Matches("<img width=\"600\" height=\"300\" class=\"promo__image\" src=\"http://localhost/files/[a-z0-9]{8}/moon\\.png\\?w=600&amp;h=300&amp;s=[A-Za-z0-9_-]{22}\"", html);
  }

  [Fact]
  public async Task Get_ObjectOfExcludedClass_Returns404()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/banners/saturn-{Guid.NewGuid():N}";

    // The banners have the URLs (where they lead), but they aren't the pages themselves.
    await content.CreateObjectAsync(this.Factory.Banner, new { title = new { en = "Saturn: rings included" }, url, isPublished = true }, culture: "*");

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  [Fact]
  public async Task Menu_ItemOfCurrentPageAndItsAncestors_AreActive()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Mars: pack light" }, url = "/tours/mars", isPublished = true }, culture: "*");

    string html = await this.GetHtmlAsync("/tours/mars");

    // Each level has its own classes, so it can be styled separately.
    Assert.Contains("<div class=\"menu__item menu__item--active\"><a class=\"menu__item-name menu__item-name--active\" href=\"/tours\">Tours</a><div class=\"menu__items-level-2\">", html);
    Assert.Contains("<div class=\"menu__item-level-2 menu__item--active-level-2\"><a class=\"menu__item-name-level-2 menu__item-name--active-level-2\" href=\"/tours/mars\">Mars</a>", html);
    Assert.Contains("<div class=\"menu__item\"><a class=\"menu__item-name\" href=\"/contacts\">Contacts</a>", html);
  }

  [Fact]
  public async Task Get_Draft_Returns404()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string url = $"/tours/venus-{Guid.NewGuid():N}";

    // The editors are still writing it, so the visitors don't see it yet.
    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Venus: bring a fan" }, url }, culture: "*");

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  [Fact]
  public async Task Get_DraftWithPreviewToken_IsShownButNotCachedOrIndexed()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string url = $"/tours/mercury-{Guid.NewGuid():N}";
    int id = await content.CreateObjectIdAsync(this.Factory.Page, new { title = new { en = "Mercury: mind the sun" }, url }, culture: "*");
    string token = (await admin.GetJsonAsync($"{this.Factory.Page.Url}/{id}/preview-token"))["token"]!.GetValue<string>();
    HttpResponseMessage preview = await this.Anonymous.GetAsync($"{url}?preview={Uri.EscapeDataString(token)}");

    // Anyone with the link sees the draft (e.g. the one the editor sent it to), the others still don't.
    Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
    Assert.Contains("<h1>Mercury: mind the sun</h1>", await preview.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    Assert.True(preview.Headers.CacheControl?.NoStore);
    Assert.Equal("noindex", preview.Headers.GetValues("X-Robots-Tag").Single());
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  [Fact]
  public async Task Get_DraftWithPreviewTokenOfOtherObjectOrForged_Returns404()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string url = $"/tours/pluto-{Guid.NewGuid():N}";
    int id = await content.CreateObjectIdAsync(this.Factory.Page, new { title = new { en = "Pluto: still a planet to us" }, url }, culture: "*");
    int otherId = await content.CreateObjectIdAsync(this.Factory.Page, new { title = new { en = "Ceres: small but proud" }, url = $"/tours/ceres-{Guid.NewGuid():N}" }, culture: "*");
    string otherToken = (await admin.GetJsonAsync($"{this.Factory.Page.Url}/{otherId}/preview-token"))["token"]!.GetValue<string>();
    string token = (await admin.GetJsonAsync($"{this.Factory.Page.Url}/{id}/preview-token"))["token"]!.GetValue<string>();

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{url}?preview={Uri.EscapeDataString(otherToken)}")).StatusCode);
    // A prolonged token isn't valid, as the expiration time is signed.
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{url}?preview=9{Uri.EscapeDataString(token)}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{url}?preview=nonsense")).StatusCode);
  }

  [Fact]
  public async Task Api_DraftWithPreviewToken_IsReturned()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string url = $"/tours/saturn-{Guid.NewGuid():N}";
    int id = await content.CreateObjectIdAsync(this.Factory.Page, new { title = new { en = "Saturn: rings at sunset" }, url }, culture: "*");
    string token = Uri.EscapeDataString((await admin.GetJsonAsync($"{this.Factory.Page.Url}/{id}/preview-token"))["token"]!.GetValue<string>());
    ApiClient viewer = (await this.CreateUserAsync("Content.View")).Client;

    // A site on another platform shows the draft by the same link (it passes the token to the API).
    Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync($"/api/v1/objects?url={url}")).StatusCode);
    Assert.Equal(id, (await viewer.GetJsonAsync($"/api/v1/objects?url={url}&preview={token}"))["id"]!.GetValue<int>());
    Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync($"{this.Factory.Page.Url}/{id}")).StatusCode);
    Assert.Equal(id, (await viewer.GetJsonAsync($"{this.Factory.Page.Url}/{id}?preview={token}"))["id"]!.GetValue<int>());
  }

  [Fact]
  public async Task GetPreviewToken_OnlyForOnesWhoManageObjects()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    int id = await content.CreateObjectIdAsync(this.Factory.Page, new { title = new { en = "Jupiter: no landing" }, url = $"/tours/jupiter-{Guid.NewGuid():N}" }, culture: "*");
    string tokenUrl = $"{this.Factory.Page.Url}/{id}/preview-token";

    // The viewers don't see the drafts, so they don't get their previews either.
    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.GetAsync(tokenUrl)).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await (await this.CreateUserAsync("Content.View")).Client.GetAsync(tokenUrl)).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await (await this.CreateUserAsync("Content.Manage")).Client.GetAsync(tokenUrl)).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await (await this.AdminAsync()).GetAsync($"{this.Factory.Page.Url}/{int.MaxValue}/preview-token")).StatusCode);
  }

  [Theory]
  [InlineData("/nowhere-to-fly")]
  [InlineData("/uk/about")]
  public async Task Get_UnknownUrl_Returns404(string url)
  {
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  [Fact]
  public async Task Get_ApiAndFiles_AreNotPages()
  {
    // The other endpoints keep working, the pages are the fallback only.
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync("/api/v1/installation")).StatusCode);
  }

  // Returns the HTML of the page without the whitespace between the tags, so it doesn't depend on the line endings of
  // the views.
  private async Task<string> GetHtmlAsync(string url)
  {
    string html = await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    return Regex.Replace(html, @">\s+<", "><");
  }
}
