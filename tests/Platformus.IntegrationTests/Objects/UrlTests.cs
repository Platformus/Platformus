// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// The URL members: their values are unique among all the objects, and the objects can be found by them.
/// </summary>
public class UrlTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public UrlTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Create_UrlOfObjectOfAnotherClass_Returns400()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");
    TestClass post = await this.CreateClassWithUrlAsync(content, "Post");
    string url = $"/moon-weekend-{Guid.NewGuid():N}";

    await content.CreateObjectIdAsync(page, new { title = "Weekend on the Moon", url });

    // The URL is taken, even by an object of another class: a website wouldn't know which one to show.
    Assert.Equal(["url"], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(post.Url, new { title = "Moon weekend: the review", url })));
  }

  [Fact]
  public async Task Edit_KeepingOwnUrl_Succeeds()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");
    string url = $"/mars-camp-{Guid.NewGuid():N}";
    int id = await content.CreateObjectIdAsync(page, new { title = "Mars camp", url });
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(page.Url, new { id, title = "Mars camp for the whole family", url })).StatusCode);
    Assert.Equal(url, (await admin.GetJsonAsync($"{page.Url}/{id}"))["url"]!.GetValue<string>());
  }

  [Theory]
  [InlineData("about")]
  [InlineData("/about/")]
  [InlineData("/about//team")]
  [InlineData("/about us")]
  [InlineData("/about?crew=all")]
  [InlineData("/about#crew")]
  public async Task Create_InvalidUrl_Returns400(string url)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");

    Assert.Equal(["url"], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(page.Url, new { title = "About the crew", url })));
  }

  [Fact]
  public async Task Get_FilteredByUrl_ReturnsTheObject()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");
    string url = $"/venus-flyby-{Guid.NewGuid():N}";

    await content.CreateObjectIdAsync(page, new { title = "Venus flyby", url = $"{url}-old" });

    int id = await content.CreateObjectIdAsync(page, new { title = "Venus flyby", url });
    JsonNode objects = await (await this.AdminAsync()).GetJsonAsync($"{page.Url}?url.equals={Uri.EscapeDataString(url)}");

    Assert.Equal([id], objects.AsArray().Select(r => r!["id"]!.GetValue<int>()));
  }

  [Fact]
  public async Task GetByUrl_PublishedObjectOfPublicClass_ReturnsClassAndRecordToAnyone()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");
    string url = $"/tours/jupiter-{Guid.NewGuid():N}";

    await content.EnableApiMethodAsync(page, "GET");

    int id = await content.CreateObjectIdAsync(page, new { title = "Jupiter: the grand tour", url, isPublished = true });
    JsonNode json = await this.Anonymous.GetJsonAsync($"/api/v1/objects?url={Uri.EscapeDataString(url)}&fields=title");

    // The class code is returned even if it's not in the fields, as the ID.
    Assert.Equal(page.Code, json["classCode"]!.GetValue<string>());
    Assert.Equal(id, json["id"]!.GetValue<int>());
    Assert.Equal("Jupiter: the grand tour", json["title"]!.GetValue<string>());
    Assert.Null(json["url"]);
  }

  [Fact]
  public async Task GetByUrl_LocalizableValues_AreInTheCulture()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.EnsureCultureAsync("uk", "Ukrainian");

    TestClass page = await content.CreateClassAsync("Page");
    string url = $"/tours/saturn-{Guid.NewGuid():N}";

    await content.AddMemberAsync(page, "title", "singleLinePlainText", isLocalizable: true);
    await content.AddMemberAsync(page, "url", "url");
    await content.CreateObjectIdAsync(page, new { title = new { en = "Rings of Saturn", uk = "Кільця Сатурна" }, url, isPublished = true }, culture: "*");

    JsonNode json = await (await this.AdminAsync()).GetJsonAsync($"/api/v1/objects?url={Uri.EscapeDataString(url)}&culture=uk");

    Assert.Equal("Кільця Сатурна", json["title"]!.GetValue<string>());
  }

  [Fact]
  public async Task GetByUrl_Draft_IsFoundByManagersOnly()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Page");
    string url = $"/tours/pluto-{Guid.NewGuid():N}";

    await content.EnableApiMethodAsync(page, "GET");
    await content.CreateObjectIdAsync(page, new { title = "Pluto: coming soon", url });

    // The manager previews the draft first, and the response (it's cached) isn't given to the visitors.
    Assert.Equal(HttpStatusCode.OK, (await (await this.AdminAsync()).GetAsync($"/api/v1/objects?url={Uri.EscapeDataString(url)}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/api/v1/objects?url={Uri.EscapeDataString(url)}")).StatusCode);
  }

  [Fact]
  public async Task GetByUrl_ObjectOfNonPublicClass_IsNotFoundByVisitors()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass page = await this.CreateClassWithUrlAsync(content, "Secret");
    string url = $"/crew-only/{Guid.NewGuid():N}";

    await content.CreateObjectIdAsync(page, new { title = "Where we hide the space snacks", url, isPublished = true });

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/api/v1/objects?url={Uri.EscapeDataString(url)}")).StatusCode);
  }

  [Theory]
  [InlineData("/api/v1/objects?url=/nowhere-to-fly", HttpStatusCode.NotFound)]
  [InlineData("/api/v1/objects", HttpStatusCode.BadRequest)]
  public async Task GetByUrl_UnknownOrMissingUrl_ReturnsError(string path, HttpStatusCode expected)
  {
    Assert.Equal(expected, (await this.Anonymous.GetAsync(path)).StatusCode);
  }

  // Creates a class (of the pages of the space travel agency site) with a title and a URL.
  private async Task<TestClass> CreateClassWithUrlAsync(ContentBuilder content, string prefix)
  {
    TestClass @class = await content.CreateClassAsync(prefix);

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.AddMemberAsync(@class, "url", "url");
    return @class;
  }
}
