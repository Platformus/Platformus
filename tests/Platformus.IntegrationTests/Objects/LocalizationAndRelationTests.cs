// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// The localizable values and the relations between the objects.
/// </summary>
public class LocalizationAndRelationTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public LocalizationAndRelationTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task WriteInOneCulture_KeepsTheOther()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Weekend on the Moon", body = "<p>Pack a warm sweater.</p>" }, "en");

    // The object is replaced in the culture only, so the values in the other cultures stay.
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync($"{model.Tour.Url}?culture=uk", new { id, title = "Вихідні на Місяці" })).StatusCode);

    Assert.Equal("Weekend on the Moon", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=en"))["title"]!.GetValue<string>());
    Assert.Equal("Вихідні на Місяці", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=uk"))["title"]!.GetValue<string>());
    Assert.Equal("<p>Pack a warm sweater.</p>", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=en"))["body"]!.GetValue<string>());
  }

  [Fact]
  public async Task AllCultures_ReadAndWriteDictionaries()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    string imageId = (await content.UploadFileAsync("moon.png", ContentBuilder.Png))["id"]!.GetValue<string>();

    await admin.PutAsync("/api/v1/files", new { id = imageId, name = "moon.png", localizedFiles = new[] { new { culture = new { id = "en" }, alt = "The Moon at night" }, new { culture = new { id = "uk" }, alt = "Місяць уночі" } } });

    int id = await content.CreateObjectIdAsync(model.Tour, new { title = new { en = "Weekend on the Moon", uk = "Вихідні на Місяці" }, image = imageId }, "*");
    JsonNode @object = await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=*");

    Assert.Equal("Weekend on the Moon", @object["title"]!["en"]!.GetValue<string>());
    Assert.Equal("Вихідні на Місяці", @object["title"]!["uk"]!.GetValue<string>());
    Assert.Equal("The Moon at night", @object["image"]!["alt"]!["en"]!.GetValue<string>());
    Assert.Equal("Місяць уночі", @object["image"]!["alt"]!["uk"]!.GetValue<string>());
  }

  [Fact]
  public async Task AllCultures_PutClearsMissingCulturesAndPatchChangesOne()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = new { en = "Weekend on the Moon", uk = "Вихідні на Місяці" }, body = new { en = "<p>Pack a warm sweater.</p>", uk = "<p>Візьміть светр.</p>" } }, "*");

    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync($"{model.Tour.Url}?culture=*", new { id, title = new { en = "Moon weekend" } })).StatusCode);

    JsonNode replaced = await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=*");

    Assert.Equal("Moon weekend", replaced["title"]!["en"]!.GetValue<string>());
    Assert.Null(replaced["title"]!["uk"]);
    Assert.Null(replaced["body"]?["en"]);

    HttpResponseMessage response = await admin.PatchAsync($"{model.Tour.Url}/{id}?culture=*", new[] { new { op = "add", path = "/title/uk", value = "Місячні вихідні" } });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

    JsonNode patched = await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=*");

    Assert.Equal("Moon weekend", patched["title"]!["en"]!.GetValue<string>());
    Assert.Equal("Місячні вихідні", patched["title"]!["uk"]!.GetValue<string>());
  }

  [Fact]
  public async Task Write_UnknownCulture_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    TestContentModel model = await new ContentBuilder(admin).CreateContentModelAsync();

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{model.Tour.Url}?culture=xx", new { title = "Weekend on the Moon" })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{model.Tour.Url}?culture=*", new { title = new { en = "Weekend on the Moon", xx = "Weekend on the Moon" } })).StatusCode);
  }

  [Fact]
  public async Task Read_CultureWithoutTranslation_ReturnsNull()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Weekend on the Moon" }, "en");

    Assert.Null((await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=uk"))["title"]);
  }

  [Fact]
  public async Task NotLocalizableMember_IsSameInAllCultures()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Вихідні на Місяці", summary = "3 days, 2 moonwalks" }, "uk");

    Assert.Equal("3 days, 2 moonwalks", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=en"))["summary"]!.GetValue<string>());
    Assert.Equal("3 days, 2 moonwalks", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=*"))["summary"]!.GetValue<string>());
  }

  [Fact]
  public async Task Read_WithoutCulture_UsesDefaultCultureOfSiteNotOfServer()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Weekend on the Moon" }, "en");

    // The request doesn't set a culture, so the values are returned in the default one of the site, whatever the
    // culture of the server (its operating system) is.
    Assert.Equal("Weekend on the Moon", (await admin.GetJsonAsync($"{model.Tour.Url}/{id}"))["title"]?.GetValue<string>());
  }

  [Fact]
  public async Task Relations_KeepOrder()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int tag1 = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });
    int tag2 = await content.CreateObjectIdAsync(model.Tag, new { title = "Family" });
    int tag3 = await content.CreateObjectIdAsync(model.Tag, new { title = "Pets allowed" });
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Mars flyby", tags = new[] { tag3, tag1, tag2 } });

    Assert.Equal([tag3, tag1, tag2], await this.GetTagsAsync(admin, model, id));

    await admin.PatchAsync($"{model.Tour.Url}/{id}", new[] { new { op = "replace", path = "/tags", value = new[] { tag2, tag3 } } });
    Assert.Equal([tag2, tag3], await this.GetTagsAsync(admin, model, id));
  }

  [Fact]
  public async Task Include_ReplacesIdsWithObjectsInSameCulture()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int categoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Weekends", isPublished = true });
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G", isPublished = true });
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Mars flyby", category = categoryId, tags = new[] { tagId } });
    JsonNode @object = await admin.GetJsonAsync($"{model.Tour.Url}/{id}?culture=en&include=category,tags");

    Assert.Equal("Weekends", @object["category"]!["title"]!.GetValue<string>());
    Assert.Equal("Zero-G", @object["tags"]![0]!["title"]!.GetValue<string>());
  }

  [Fact]
  public async Task Include_DraftsAreHiddenFromThoseWhoCantManage()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int draftCategoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Black hole dives" });
    int draftTagId = await content.CreateObjectIdAsync(model.Tag, new { title = "No way back" });
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G", isPublished = true });
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Mars flyby", category = draftCategoryId, tags = new[] { draftTagId, tagId }, isPublished = true });
    TestUser viewer = await this.CreateUserAsync("Content.View");
    JsonNode @object = await viewer.Client.GetJsonAsync($"{model.Tour.Url}/{id}?culture=en&include=category,tags");

    Assert.Null(@object["category"]);
    Assert.Equal([tagId], @object["tags"]!.AsArray().Select(t => t!["id"]!.GetValue<int>()));
  }

  [Fact]
  public async Task Include_DraftsOfRelatedClass_NeedPermissionForIt()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int draftCategoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Black hole dives" });
    int id = await content.CreateObjectIdAsync(model.Tour, new { title = "Mars flyby", category = draftCategoryId });
    string token = Uri.EscapeDataString((await admin.GetJsonAsync($"{model.Tour.Url}/{id}/preview-token"))["token"]!.GetValue<string>());
    TestUser viewer = await this.CreateUserAsync("Content.View");
    TestUser tourEditor = await this.CreateUserAsync("Content.View", $"Content.{model.Tour.Code}.Manage");
    string url = $"{model.Tour.Url}/{id}?culture=en&include=category";

    // The preview is of the tour only, and the editor of the tours can't see the drafts of the categories.
    Assert.Null((await viewer.Client.GetJsonAsync($"{url}&preview={token}"))["category"]);
    Assert.Null((await tourEditor.Client.GetJsonAsync(url))["category"]);
    Assert.Equal(draftCategoryId, (await admin.GetJsonAsync(url))["category"]!["id"]!.GetValue<int>());
  }

  [Fact]
  public async Task Relation_ToWrongClassOrMissingObject_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });

    Assert.Equal(["category"], await GetValidationErrorsAsync(await admin.PostAsync($"{model.Tour.Url}?culture=en", new { title = "Mars flyby", category = tagId })));
    Assert.Equal(["tags"], await GetValidationErrorsAsync(await admin.PostAsync($"{model.Tour.Url}?culture=en", new { title = "Mars flyby", tags = new[] { 999999 } })));
  }

  [Theory]
  [InlineData("title")]
  [InlineData("nope")]
  public async Task Include_NotRelation_Returns400(string include)
  {
    ApiClient admin = await this.AdminAsync();
    TestContentModel model = await new ContentBuilder(admin).CreateContentModelAsync();

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{model.Tour.Url}?include={include}")).StatusCode);
  }

  [Fact]
  public async Task List_WithIncludes_RunsSameNumberOfQueriesForAnyNumberOfObjects()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int categoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Weekends" });
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });

    for (int i = 0; i < 50; i++)
      await content.CreateObjectIdAsync(model.Tour, new { title = $"Mars flyby #{i + 1}", category = categoryId, tags = new[] { tagId } });

    int few = await this.CountQueriesAsync(admin, $"{model.Tour.Url}?culture=en&include=category,tags&limit=5");
    int many = await this.CountQueriesAsync(admin, $"{model.Tour.Url}?culture=en&include=category,tags&limit=50");

    Assert.Equal(few, many);
  }

  private async Task<int> CountQueriesAsync(ApiClient admin, string url)
  {
    // The cache would answer without the queries, so the URL is made unique.
    this.Factory.SqlCommands.Reset();
    await admin.GetJsonAsync($"{url}&nocache={Guid.NewGuid():N}");
    return this.Factory.SqlCommands.Count;
  }

  private async Task<List<int>> GetTagsAsync(ApiClient admin, TestContentModel model, int id)
  {
    return (await admin.GetJsonAsync($"{model.Tour.Url}/{id}"))["tags"]!.AsArray().Select(t => t!.GetValue<int>()).ToList();
  }
}
