// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The cultures of the site are managed in the admin panel: the created ones and the default one are used at once,
/// without restarting the app.
/// </summary>
public class WebsiteCultureManagementTests : IntegrationTest<WebsiteCultureSegmentFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteCultureManagementTests(WebsiteCultureSegmentFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task CreateCulture_ItsUrlsWorkAtOnce()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string url = $"/tours/saturn-{Guid.NewGuid():N}";

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/pl{url}")).StatusCode);

    await content.EnsureCultureAsync("pl", "Polski");
    await content.CreateObjectAsync(this.Factory.Page, new { title = new { en = "Saturn: mind the rings", uk = "Сатурн: обережно з кільцями", pl = "Saturn: uwaga na pierścienie" }, url, isPublished = true }, culture: "*");

    string html = await (await this.Anonymous.GetAsync($"/pl{url}")).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    Assert.Contains("<h1>Saturn: uwaga na pierścienie</h1>", html);
    Assert.Contains("<p class=\"culture\">pl</p>", html);
  }

  [Fact]
  public async Task CreateDefaultCulture_ReplacesPreviousDefaultOne()
  {
    ApiClient admin = await this.AdminAsync();

    await admin.PostJsonAsync("/api/v1/cultures", new { id = "de", name = "Deutsch", isDefault = true });

    JsonArray cultures = (await admin.GetJsonAsync("/api/v1/cultures")).AsArray();

    Assert.Equal(["de"], cultures.Where(c => c!["isDefault"]!.GetValue<bool>()).Select(c => c!["id"]!.GetValue<string>()));

    // The visitor without a language of the browser gets the site in the new default culture.
    HttpResponseMessage response = await this.Anonymous.GetAsync("/");

    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    Assert.Equal("/de", response.Headers.Location?.OriginalString);
  }
}
