// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// The objects API: the values of all the member types, the validation, and the life cycle.
/// </summary>
public class ObjectTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public ObjectTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task CreateAndGet_AllMemberTypes_ReturnSameValues()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestContentModel model = await content.CreateContentModelAsync();
    string imageId = (await content.UploadFileAsync("moon.png", ContentBuilder.Png))["id"]!.GetValue<string>();
    string manualId = (await content.UploadFileAsync("safety-briefing.pdf", "%PDF-1.4"u8.ToArray()))["id"]!.GetValue<string>();
    int categoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Weekends" });
    int tag1Id = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });
    int tag2Id = await content.CreateObjectIdAsync(model.Tag, new { title = "Family" });
    int id = await content.CreateObjectIdAsync(model.Tour, new {
      title = "Weekend on the Moon",
      summary = "Liftoff on Friday.\nBack home by Monday.",
      body = "<p>Don't forget your helmet.</p>",
      flag = true,
      count = 42,
      price = 19.99m,
      day = "2026-03-29",
      moment = "2026-03-29T02:30:00Z",
      image = imageId,
      manual = new { id = manualId },
      category = categoryId,
      tags = new[] { tag2Id, tag1Id },
      color = "green",
      colors = new[] { "blue", "red" }
    });

    JsonNode @object = await (await this.AdminAsync()).GetJsonAsync($"{model.Tour.Url}/{id}?culture=en");

    Assert.Equal("Weekend on the Moon", @object["title"]!.GetValue<string>());
    Assert.Equal("Liftoff on Friday.\nBack home by Monday.", @object["summary"]!.GetValue<string>());
    Assert.Equal("<p>Don't forget your helmet.</p>", @object["body"]!.GetValue<string>());
    Assert.True(@object["flag"]!.GetValue<bool>());
    Assert.Equal(42, @object["count"]!.GetValue<int>());
    Assert.Equal(19.99m, @object["price"]!.GetValue<decimal>());
    Assert.Equal("2026-03-29T00:00:00", @object["day"]!.GetValue<string>());
    Assert.Equal("2026-03-29T02:30:00Z", @object["moment"]!.GetValue<string>());
    Assert.Equal(imageId, @object["image"]!["id"]!.GetValue<string>());
    Assert.Equal("image/png", @object["image"]!["contentType"]!.GetValue<string>());
    Assert.EndsWith(".pdf", @object["manual"]!["url"]!.GetValue<string>());
    Assert.Equal(categoryId, @object["category"]!.GetValue<int>());
    Assert.Equal([tag2Id, tag1Id], @object["tags"]!.AsArray().Select(t => t!.GetValue<int>()));
    Assert.Equal("green", @object["color"]!.GetValue<string>());
    Assert.Equal(["blue", "red"], @object["colors"]!.AsArray().Select(c => c!.GetValue<string>()));
  }

  [Theory]
  [InlineData("<p onclick=\"steal()\">Hi<script>steal()</script><img src=\"/moon.png\" onerror=\"steal()\"></p>", "<p>Hi<img src=\"/moon.png\"></p>")]
  [InlineData("<a href=\"javascript:steal()\">Book</a> <a href=\"mailto:crew@example.com\">Write</a>", "<a>Book</a> <a href=\"mailto:crew@example.com\">Write</a>")]
  [InlineData("<form action=\"https://example.com\"><input type=\"password\"></form><p>Ready</p>", "<p>Ready</p>")]
  [InlineData("<iframe src=\"//www.youtube.com/embed/launch\"></iframe><iframe src=\"https://example.com/\"></iframe>", "<iframe src=\"//www.youtube.com/embed/launch\"></iframe>")]
  [InlineData("<h2 id=\"crew\">Crew</h2><p style=\"text-align: center\">Four seats</p>", "<h2 id=\"crew\">Crew</h2><p style=\"text-align: center\">Four seats</p>")]
  public async Task Html_UnsafeParts_AreRemoved(string html, string expected)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestContentModel model = await content.CreateContentModelAsync();
    JsonNode @object = await content.CreateObjectAsync(model.Tour, new { body = html });

    Assert.Equal(expected, @object["body"]!.GetValue<string>());
  }

  [Fact]
  public async Task Html_InAllCultures_IsSanitizedInEach()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestContentModel model = await content.CreateContentModelAsync();
    int id = await content.CreateObjectIdAsync(model.Tour, new { body = new { en = "<p>Hi<script>steal()</script></p>", uk = "<p>Привіт<script>steal()</script></p>" } });

    JsonNode @object = await (await this.AdminAsync()).GetJsonAsync($"{model.Tour.Url}/{id}?culture=uk");

    Assert.Equal("<p>Привіт</p>", @object["body"]!.GetValue<string>());
  }

  [Theory]
  [InlineData("2026-03-29T02:30:00Z", "2026-03-29T02:30:00Z")]
  [InlineData("2026-10-25T03:30:00+03:00", "2026-10-25T00:30:00Z")]
  [InlineData("2026-12-31T23:59:59-05:00", "2027-01-01T04:59:59Z")]
  public async Task DateTime_WithOffset_IsReturnedInUtc(string value, string expected)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    JsonNode @object = await content.CreateObjectAsync(@class, new { moment = value });

    Assert.Equal(expected, @object["moment"]!.GetValue<string>());
  }

  [Fact]
  public async Task DateTime_WithoutOffset_Returns400()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);

    // A moment without an offset is ambiguous (the local time of whom?), so it isn't taken for UTC.
    Assert.Equal(["moment"], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(@class.Url, new { moment = "2026-07-01T12:00:00" })));
  }

  [Theory]
  [InlineData("2026-03-20T10:30:00")]
  [InlineData("2026-03-20T00:00:00Z")]
  [InlineData("2026-03-20T00:00:00+02:00")]
  public async Task Date_WithTimeOrOffset_Returns400(string value)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Birthday");

    await content.AddMemberAsync(@class, "day", "date");

    Assert.Equal(["day"], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(@class.Url, new { day = value })));
  }

  [Fact]
  public async Task Filter_MomentWithOffset_IsConvertedToUtc()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int earlyId = await content.CreateObjectIdAsync(@class, new { title = "Gemini 4", moment = "2026-07-01T08:00:00Z" });
    int lateId = await content.CreateObjectIdAsync(@class, new { title = "Gemini 5", moment = "2026-07-01T10:00:00Z" });

    // 12:00 in Kyiv in summer is 09:00 UTC, and a moment without an offset in a filter is UTC.
    Assert.Equal([lateId], await this.GetIdsAsync(@class, $"moment.from={Uri.EscapeDataString("2026-07-01T12:00:00+03:00")}"));
    Assert.Equal([earlyId], await this.GetIdsAsync(@class, "moment.to=2026-07-01T09:00:00"));
  }

  [Theory]
  [InlineData("0.1")]
  [InlineData("123456789.123456")]
  [InlineData("-5.5")]
  [InlineData("0")]
  [InlineData("79228162514264.337593543950335")]
  public async Task Decimal_KeepsPrecision(string value)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    JsonNode @object = await content.CreateObjectAsync(@class, $"{{\"price\":{value}}}");

    Assert.Equal(decimal.Parse(value, CultureInfo.InvariantCulture), @object["price"]!.GetValue<decimal>());
  }

  [Theory]
  [InlineData("2147483647", true)]
  [InlineData("-2147483648", true)]
  [InlineData("1.5", false)]
  [InlineData("1e3", true)]
  public async Task Integer_AcceptsWholeNumbersOnly(string value, bool isValid)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    HttpResponseMessage response = await (await this.AdminAsync()).PostAsync(@class.Url, $"{{\"count\":{value}}}");

    if (isValid)
      Assert.Equal(decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture), (await ApiClient.ReadJsonAsync(response, HttpStatusCode.Created))["count"]!.GetValue<decimal>());

    else Assert.Equal(["count"], await GetValidationErrorsAsync(response));
  }

  [Theory]
  [InlineData("{\"title\":\"A long, long weekend on the far side of the Moon!!!\"}", "title")]
  [InlineData("{\"title\":\"Mars flyby\",\"count\":-1}", "count")]
  [InlineData("{\"title\":\"Mars flyby\",\"count\":1001}", "count")]
  [InlineData("{\"title\":\"Mars flyby\",\"color\":\"purple\"}", "color")]
  [InlineData("{\"title\":\"Mars flyby\",\"colors\":[\"red\",\"purple\"]}", "colors")]
  [InlineData("{\"title\":\"Mars flyby\",\"color\":[\"red\",\"blue\"]}", "color")]
  [InlineData("{\"title\":\"Mars flyby\",\"tags\":[{TAG},{TAG},{TAG},{TAG}]}", "tags")]
  [InlineData("{\"title\":\"Mars flyby\",\"category\":[{CATEGORY},{CATEGORY}]}", "category")]
  [InlineData("{\"title\":\"Mars flyby\",\"category\":{TAG}}", "category")]
  [InlineData("{\"title\":\"Mars flyby\",\"manual\":\"{TEXTFILE}\"}", "manual")]
  [InlineData("{\"title\":\"Mars flyby\",\"image\":\"zzzzzzzz\"}", "image")]
  [InlineData("{\"title\":\"Mars flyby\",\"image\":999999}", "image")]
  public async Task Create_InvalidValue_Returns400WithMemberCodeInCamelCase(string body, string errorKey)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestContentModel model = await content.CreateContentModelAsync();
    int categoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Weekends" });
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });
    string textFileId = (await content.UploadFileAsync("packing-list.txt", "Helmet, towel, toothbrush"u8.ToArray()))["id"]!.GetValue<string>();
    string json = body.Replace("{TAG}", tagId.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
      .Replace("{CATEGORY}", categoryId.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
      .Replace("{TEXTFILE}", textFileId, StringComparison.Ordinal);

    Assert.Equal([errorKey], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync($"{model.Tour.Url}?culture=en", json)));
  }

  [Fact]
  public async Task Create_InvalidValue_ErrorIsKeyedByCodeInCamelCase()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Keyed");

    // The API names a member by its code in camel case.
    await content.AddMemberAsync(@class, "HeadingText", "singleLinePlainText", new { IsRequired = true });

    Assert.Equal(["headingText"], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(@class.Url, new { headingText = "" })));
  }

  [Fact]
  public async Task Create_RequiredLocalizableMemberEmptyInOneCulture_Returns400()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.EnsureCultureAsync("uk", "Ukrainian");

    TestClass @class = await content.CreateClassAsync("Required");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText", new { IsRequired = true }, isLocalizable: true);

    // A required localizable value is required in each culture.
    HttpResponseMessage response = await (await this.AdminAsync()).PostAsync($"{@class.Url}?culture=*", new { title = new { en = "Liftoff", uk = "" } });

    Assert.Equal(["title"], await GetValidationErrorsAsync(response));
  }

  [Theory]
  [InlineData("{\"nope\":1}", "nope")]
  [InlineData("{\"count\":\"abc\"}", "count")]
  [InlineData("{\"flag\":\"yes\"}", "flag")]
  [InlineData("{\"moment\":\"tomorrow\"}", "moment")]
  [InlineData("{\"moment\":12}", "moment")]
  [InlineData("{\"title\":5}", "title")]
  public async Task Create_UnknownMemberOrWrongJsonType_Returns400(string body, string errorKey)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);

    Assert.Equal([errorKey], await GetValidationErrorsAsync(await (await this.AdminAsync()).PostAsync(@class.Url, body)));
  }

  [Fact]
  public async Task Create_SecondObjectOfSingleton_Returns400()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Home", isSingleton: true);

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.CreateObjectIdAsync(@class, new { title = "Welcome aboard" });

    Assert.Equal(HttpStatusCode.BadRequest, (await (await this.AdminAsync()).PostAsync(@class.Url, new { title = "Welcome aboard again" })).StatusCode);
  }

  [Fact]
  public async Task Create_IsDraftUnlessPublishedExplicitly()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    HttpResponseMessage draftResponse = await (await this.AdminAsync()).PostAsync(@class.Url, new { title = "Countdown" });
    JsonNode draft = await ApiClient.ReadJsonAsync(draftResponse, HttpStatusCode.Created);
    JsonNode published = await content.CreateObjectAsync(@class, new { title = "Liftoff", isPublished = true });

    Assert.False(draft["isPublished"]!.GetValue<bool>());
    Assert.Equal("Countdown", draft["title"]!.GetValue<string>());
    Assert.True(published["isPublished"]!.GetValue<bool>());
  }

  [Fact]
  public async Task Post_ReturnsLocationOfObject()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    HttpResponseMessage response = await admin.PostAsync(@class.Url, new { title = "Vostok 1" });
    int id = (await ApiClient.ReadJsonAsync(response, HttpStatusCode.Created))["id"]!.GetValue<int>();

    Assert.Equal($"{@class.Url}/{id}", response.Headers.Location?.OriginalString);
  }

  [Fact]
  public async Task Put_ReplacesAllMembers()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(@class, new { title = "Apollo 11", summary = "One small step", count = 1, isPublished = true });

    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync(@class.Url, new { id, title = "Apollo 11, the landing" })).StatusCode);

    // The missing members are cleared, and the object is a draft again, as a new one.
    JsonNode @object = await admin.GetJsonAsync($"{@class.Url}/{id}");

    Assert.Equal("Apollo 11, the landing", @object["title"]!.GetValue<string>());
    Assert.Null(@object["summary"]);
    Assert.Null(@object["count"]);
    Assert.False(@object["isPublished"]!.GetValue<bool>());
  }

  [Fact]
  public async Task Put_WithoutId_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);

    Assert.Equal(["id"], await GetValidationErrorsAsync(await admin.PutAsync(@class.Url, new { title = "Apollo 13" })));
  }

  [Theory]
  [InlineData("POST", "")]
  [InlineData("PUT", "null")]
  [InlineData("PATCH", "{}")]
  [InlineData("PATCH", "not json")]
  public async Task Write_InvalidBody_Returns400(string method, string body)
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(@class, new { title = "Apollo 11" });
    string url = method == "PATCH" ? $"{@class.Url}/{id}" : @class.Url;
    string contentType = method == "PATCH" ? "application/json-patch+json" : "application/json";

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.SendAsync(new HttpMethod(method), url, new StringContent(body, Encoding.UTF8, contentType))).StatusCode);
  }

  [Fact]
  public async Task Patch_SomeMembers_KeepsTheOthersAndRemoveClears()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(@class, new { title = "Apollo 11", summary = "One small step", count = 1, isPublished = true });
    HttpResponseMessage response = await admin.PatchAsync($"{@class.Url}/{id}", new object[] {
      new { op = "replace", path = "/count", value = 2 },
      new { op = "remove", path = "/summary" }
    });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

    JsonNode @object = await admin.GetJsonAsync($"{@class.Url}/{id}");

    Assert.Equal("Apollo 11", @object["title"]!.GetValue<string>());
    Assert.Null(@object["summary"]);
    Assert.Equal(2, @object["count"]!.GetValue<int>());
    Assert.True(@object["isPublished"]!.GetValue<bool>());

    // The status is changed as the admin panel unpublishes an object.
    await admin.PatchAsync($"{@class.Url}/{id}", new[] { new { op = "replace", path = "/isPublished", value = false } });

    Assert.False((await admin.GetJsonAsync($"{@class.Url}/{id}"))["isPublished"]!.GetValue<bool>());
  }

  [Theory]
  [InlineData("replace", "/created", "2026-01-01T00:00:00Z", "created")]
  [InlineData("replace", "/id", 42, "id")]
  [InlineData("add", "/nope", "Vanguard", "nope")]
  [InlineData("replace", "/count", "many", "count")]
  public async Task Patch_InvalidOperation_Returns400(string op, string path, object value, string error)
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(@class, new { title = "Apollo 11" });

    Assert.Equal([error], await GetValidationErrorsAsync(await admin.PatchAsync($"{@class.Url}/{id}", new[] { new { op, path, value } })));
    Assert.Equal("Apollo 11", (await admin.GetJsonAsync($"{@class.Url}/{id}"))["title"]!.GetValue<string>());
  }

  [Fact]
  public async Task CreatedAndModified_AreUtcAndOnlyModifiedChanges()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await this.CreateSimpleClassAsync(content);
    JsonNode created = await content.CreateObjectAsync(@class, new { title = "Apollo 12" });
    int id = created["id"]!.GetValue<int>();
    DateTime past = DateTime.UtcNow.AddMinutes(-5);

    // The object was modified long ago, so the new modification time differs for sure.
    await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.Object>().Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.Modified, past), TestContext.Current.CancellationToken));

    await admin.PatchAsync($"{@class.Url}/{id}", new[] { new { op = "replace", path = "/title", value = "Apollo 12, the second landing" } });

    JsonNode edited = await admin.GetJsonAsync($"{@class.Url}/{id}");
    DateTime createdTime = ParseUtc(created["created"]!.GetValue<string>());

    Assert.InRange(createdTime, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    Assert.Equal(created["created"]!.GetValue<string>(), edited["created"]!.GetValue<string>());
    Assert.True(ParseUtc(edited["modified"]!.GetValue<string>()) > past);
  }

  [Fact]
  public async Task ObjectOfOtherClass_IsNotFoundAndNotChanged()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass first = await this.CreateSimpleClassAsync(content);
    TestClass second = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(first, new { title = "Sputnik" });

    Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{second.Url}/{id}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync(second.Url, new { id, title = "Vanguard" })).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await admin.PatchAsync($"{second.Url}/{id}", new[] { new { op = "replace", path = "/title", value = "Vanguard" } })).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"{second.Url}/{id}")).StatusCode);
    Assert.Equal("Sputnik", (await admin.GetJsonAsync($"{first.Url}/{id}"))["title"]!.GetValue<string>());
  }

  [Fact]
  public async Task Delete_ReferencedObject_RemovesReferencesOnly()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestContentModel model = await content.CreateContentModelAsync();
    int categoryId = await content.CreateObjectIdAsync(model.Category, new { title = "Weekends" });
    int tagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Zero-G" });
    int otherTagId = await content.CreateObjectIdAsync(model.Tag, new { title = "Family" });
    int tourId = await content.CreateObjectIdAsync(model.Tour, new { title = "Mars flyby", category = categoryId, tags = new[] { tagId, otherTagId } });

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{model.Category.Url}/{categoryId}")).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{model.Tag.Url}/{tagId}")).StatusCode);

    JsonNode tour = await admin.GetJsonAsync($"{model.Tour.Url}/{tourId}?culture=en");

    Assert.Null(tour["category"]);
    Assert.Equal([otherTagId], tour["tags"]!.AsArray().Select(t => t!.GetValue<int>()));
  }

  // The related objects are never deleted with the relations, even of a hidden class and with nothing relating to them.
  [Fact]
  public async Task RemovedRelationAndDeletedObject_KeepRelatedObjects()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass block = await content.CreateClassAsync("Block", isShownInMenu: false);
    TestClass page = await content.CreateClassAsync("Page");

    await content.AddMemberAsync(block, "title", "singleLinePlainText");
    await content.AddMemberAsync(page, "title", "singleLinePlainText");
    await content.AddMemberAsync(page, "blocks", "relation", new { Class = block.Id, IsMultiple = true });

    int removedBlockId = await content.CreateObjectIdAsync(block, new { title = "Countdown timer" });
    int keptBlockId = await content.CreateObjectIdAsync(block, new { title = "Crew photo" });
    int pageId = await content.CreateObjectIdAsync(page, new { title = "Mars landing", blocks = new[] { removedBlockId, keptBlockId } });

    Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsync($"{page.Url}/{pageId}", new[] { new { op = "replace", path = "/blocks", value = new[] { keptBlockId } } })).StatusCode);
    Assert.True(await this.ExistsAsync(removedBlockId));
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{page.Url}/{pageId}")).StatusCode);
    Assert.True(await this.ExistsAsync(keptBlockId));
  }

  [Fact]
  public async Task ObjectService_MapsObjectsToTypes()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);
    int id = await content.CreateObjectIdAsync(@class, new { title = "Voyager 1", summary = "Still flying", count = 3, isPublished = true });

    using IServiceScope scope = this.Factory.Services.CreateScope();
    ObjectService service = scope.ServiceProvider.GetRequiredService<ObjectService>();
    ObjectFilter filter = new ObjectFilter { Class = new ClassFilter { Code = new StringFilter { Equals = @class.Code } } };
    TestProjection? projection = await service.GetByIdAsync<TestProjection>(id, "en", TestContext.Current.CancellationToken);

    Assert.NotNull(projection);
    Assert.Equal(id, projection.Id);
    Assert.Equal("Voyager 1", projection.TITLE);
    Assert.Equal(3, projection.Count);

    TestProjection edited = (await service.EditAsync(id, new TestProjection { TITLE = "Voyager 2", Count = 4 }, "en", TestContext.Current.CancellationToken))!;
    JsonNode @object = await (await this.AdminAsync()).GetJsonAsync($"{@class.Url}/{id}");

    // The summary isn't in the type, so it's kept.
    Assert.Equal("Voyager 2", edited.TITLE);
    Assert.Equal("Still flying", @object["summary"]!.GetValue<string>());
    Assert.Single(await service.GetAllAsync<TestProjection>(filter, cultureId: "en", cancellationToken: TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task ObjectService_ClassFilterWithOtherConditions_AppliesThemToo()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await this.CreateSimpleClassAsync(content);

    using IServiceScope scope = this.Factory.Services.CreateScope();
    ObjectService service = scope.ServiceProvider.GetRequiredService<ObjectService>();

    // The class matches the code, but it isn't a singleton, so no class matches the filter.
    ObjectFilter filter = new ObjectFilter {
      Class = new ClassFilter { Code = new StringFilter { Equals = @class.Code }, IsSingleton = new BooleanFilter { Equals = true } }
    };

    await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetAllAsync<TestProjection>(filter, cancellationToken: TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task MemberService_LocalizableMemberOfTypeWithoutLocalizations_IsRejected()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Booster");

    using IServiceScope scope = this.Factory.Services.CreateScope();
    IService<int, Member, MemberFilter> service = scope.ServiceProvider.GetRequiredService<IService<int, Member, MemberFilter>>();
    Member member = new Member { Class = new Class { Id = @class.Id }, Code = "stages", Name = "Stages", MemberTypeId = "integerNumber", IsLocalizable = true };

    // The code that creates the members (e.g. a seeder) can't bypass the rule of the API, so the values are read just by
    // the flag.
    await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(member, TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task ObjectService_ConvertsValuesWithoutLoss()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Rocket");

    await content.AddMemberAsync(@class, "size", "choice", new { Options = "small\nmedium\nlarge" });
    await content.AddMemberAsync(@class, "sizes", "choice", new { Options = "small\nmedium\nlarge", IsMultiple = true });
    await content.AddMemberAsync(@class, "code", "singleLinePlainText");
    await content.AddMemberAsync(@class, "label", "singleLinePlainText");
    await content.AddMemberAsync(@class, "thrust", "decimalNumber");
    await content.AddMemberAsync(@class, "stages", "integerNumber");
    await content.AddMemberAsync(@class, "day", "date");
    await content.AddMemberAsync(@class, "moment", "dateTime");

    Guid code = Guid.NewGuid();
    int id = await content.CreateObjectIdAsync(@class, new { size = "medium", sizes = new[] { "small", "large" }, code = code.ToString(), label = "Saturn V", thrust = 1.5m, stages = 3, day = "2026-03-20", moment = "2026-03-20T10:30:00Z" });

    using IServiceScope scope = this.Factory.Services.CreateScope();
    ObjectService service = scope.ServiceProvider.GetRequiredService<ObjectService>();
    RocketProjection rocket = (await service.GetByIdAsync<RocketProjection>(id, "en", TestContext.Current.CancellationToken))!;

    Assert.Equal(RocketSize.Medium, rocket.Size);
    Assert.Equal([RocketSize.Small, RocketSize.Large], rocket.Sizes);
    Assert.Equal(code, rocket.Code);
    Assert.Equal(new DateOnly(2026, 3, 20), rocket.Day);
    Assert.Equal(3m, rocket.Stages);

    // The values that would lose something are skipped: a number with a fraction, a time, and a text for a number.
    Assert.Null(rocket.Thrust);
    Assert.Null(rocket.Moment);
    Assert.Null(rocket.Label);

    // The enums are saved as the options.
    ObjectFilter filter = new ObjectFilter { Class = new ClassFilter { Code = new StringFilter { Equals = @class.Code } } };
    RocketProjection created = await service.CreateAsync(filter, new RocketProjection { Size = RocketSize.Large, Sizes = [RocketSize.Medium] }, "en", TestContext.Current.CancellationToken);
    JsonNode @object = await (await this.AdminAsync()).GetJsonAsync($"{@class.Url}/{created.Id}");

    Assert.Equal("large", @object["size"]!.GetValue<string>());
    Assert.Equal(["medium"], @object["sizes"]!.AsArray().Select(s => s!.GetValue<string>()));
    Assert.Equal(RocketSize.Large, created.Size);
  }

  // Creates a class (of the space missions) with a member of each simple type: title, summary, count, price, moment.
  private async Task<TestClass> CreateSimpleClassAsync(ContentBuilder content)
  {
    TestClass @class = await content.CreateClassAsync("Mission");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.AddMemberAsync(@class, "summary", "multilinePlainText");
    await content.AddMemberAsync(@class, "count", "integerNumber");
    await content.AddMemberAsync(@class, "price", "decimalNumber");
    await content.AddMemberAsync(@class, "moment", "dateTime");
    return @class;
  }

  private async Task<List<int>> GetIdsAsync(TestClass @class, string query)
  {
    JsonNode objects = await (await this.AdminAsync()).GetJsonAsync($"{@class.Url}?{query}&sort=id");

    return objects.AsArray().Select(r => r!["id"]!.GetValue<int>()).ToList();
  }

  private Task<bool> ExistsAsync(int objectId)
  {
    return this.Factory.WithDbAsync(db => db.Set<Platformus.Content.Data.Entities.Object>().AnyAsync(o => o.Id == objectId, TestContext.Current.CancellationToken));
  }

  private static DateTime ParseUtc(string value)
  {
    return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
  }

  /// <summary>
  /// Size of a rocket, matching the options of the choice members ignoring case.
  /// </summary>
  private enum RocketSize
  {
    Small,
    Medium,
    Large
  }

  /// <summary>
  /// Projection of the rockets with the properties of other types than the values of the members.
  /// </summary>
  private sealed class RocketProjection
  {
    /// <summary>
    /// Object ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Size (a choice).
    /// </summary>
    public RocketSize? Size { get; set; }

    /// <summary>
    /// Sizes (a multiple choice).
    /// </summary>
    public RocketSize[]? Sizes { get; set; }

    /// <summary>
    /// Code (a text).
    /// </summary>
    public Guid? Code { get; set; }

    /// <summary>
    /// Label (a text, not a number).
    /// </summary>
    public int? Label { get; set; }

    /// <summary>
    /// Thrust (a decimal number with a fraction).
    /// </summary>
    public int? Thrust { get; set; }

    /// <summary>
    /// Stages (an integer number).
    /// </summary>
    public decimal? Stages { get; set; }

    /// <summary>
    /// Day (a date).
    /// </summary>
    public DateOnly? Day { get; set; }

    /// <summary>
    /// Moment (a date and time, so it isn't a date only).
    /// </summary>
    public DateOnly? Moment { get; set; }
  }

  /// <summary>
  /// Projection of the missions (the property names match the member codes ignoring the case).
  /// </summary>
  private sealed class TestProjection
  {
    /// <summary>
    /// Object ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Title (the name differs from the code in the case only).
    /// </summary>
    public string? TITLE { get; set; }

    /// <summary>
    /// Count.
    /// </summary>
    public int? Count { get; set; }
  }
}
