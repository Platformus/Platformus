// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Domain.Services;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Authorization;

/// <summary>
/// The permissions of the content: the classes, the drafts, and the public API methods of the classes.
/// </summary>
public class ContentAuthorizationTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public ContentAuthorizationTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task ClassViewPermission_ReadsPublishedObjectsOfThatClassOnly()
  {
    (TestClass news, TestClass secret, int publishedId, int draftId) = await this.CreateNewsAndSecretAsync();
    TestUser user = await this.CreateUserAsync($"Content.{news.Code}.View");

    Assert.Equal([publishedId], await GetIdsAsync(user.Client, news.Url));
    Assert.Equal(HttpStatusCode.NotFound, (await user.Client.GetAsync($"{news.Url}/{draftId}")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.GetAsync(secret.Url)).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync(news.Url, new { title = "Aliens land in Kyiv" })).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.DeleteAsync($"{news.Url}/{publishedId}")).StatusCode);
  }

  [Fact]
  public async Task ClassManagePermission_ManagesObjectsOfThatClassOnly()
  {
    (TestClass news, TestClass secret, int publishedId, int draftId) = await this.CreateNewsAndSecretAsync();
    TestUser user = await this.CreateUserAsync($"Content.{news.Code}.Manage");
    int createdId = (await user.Client.PostJsonAsync(news.Url, new { title = "Comet spotted over Lviv" }))["id"]!.GetValue<int>();

    Assert.Equal([publishedId, draftId, createdId], await GetIdsAsync(user.Client, news.Url));
    Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PutAsync(news.Url, new { id = draftId, title = "Comet spotted over Odesa" })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PatchAsync($"{news.Url}/{draftId}", new[] { new { op = "replace", path = "/title", value = "Comet spotted over Kherson" } })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await user.Client.DeleteAsync($"{news.Url}/{createdId}")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.GetAsync(secret.Url)).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync(secret.Url, new { title = "Aliens land in Kyiv" })).StatusCode);
  }

  [Fact]
  public async Task PublicGet_Anonymous_ReadsPublishedOnly()
  {
    (TestClass news, _, int publishedId, int draftId) = await this.CreateNewsAndSecretAsync();
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.EnableApiMethodAsync(news, "GET");

    Assert.Equal([publishedId], await GetIdsAsync(this.Anonymous, news.Url));
    Assert.DoesNotContain(draftId, await GetIdsAsync(this.Anonymous, $"{news.Url}?isPublished.equals=false"));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{news.Url}/{draftId}")).StatusCode);
    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.PostAsync(news.Url, new { title = "Aliens land in Kyiv" })).StatusCode);
  }

  [Fact]
  public async Task PublicGet_ClassManager_SeesDrafts()
  {
    (TestClass news, _, int publishedId, int draftId) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET");

    // The permission of the class is checked before the public method, so the user is kept and sees the drafts.
    TestUser user = await this.CreateUserAsync($"Content.{news.Code}.Manage");

    Assert.Equal([publishedId, draftId], await GetIdsAsync(user.Client, news.Url));
    Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync($"{news.Url}/{draftId}")).StatusCode);
  }

  [Fact]
  public async Task PublicGet_FilterForDrafts_ReturnsNothing()
  {
    (TestClass news, _, _, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET");

    // A filter for the drafts matches nothing for the ones who can't see them (it isn't replaced, as the response would
    // contradict it).
    Assert.Empty(await GetIdsAsync(this.Anonymous, $"{news.Url}?isPublished.equals=false"));
  }

  [Fact]
  public async Task PublicGetWithPolicy_RequiresThePolicy()
  {
    (TestClass news, _, int publishedId, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET", PlatformusFactory.TestPolicyName);

    HttpResponseMessage withKey = await this.Anonymous.GetAsync(news.Url, new Dictionary<string, string> { ["X-Test-Key"] = "let-me-in" });
    HttpResponseMessage withoutKey = await this.Anonymous.GetAsync(news.Url);

    Assert.Equal([publishedId], (await ApiClient.ReadJsonAsync(withKey, HttpStatusCode.OK)).AsArray().Select(r => r!["id"]!.GetValue<int>()));
    Assert.True(withoutKey.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, ((int)withoutKey.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture));
  }

  [Fact]
  public async Task PublicGetWithMissingPolicy_IsDenied()
  {
    (TestClass news, _, _, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET");

    // The policy was removed from the code after it was set (the API doesn't let to set an unknown one).
    await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.ClassApiMethod>()
      .Where(am => am.ClassId == news.Id)
      .ExecuteUpdateAsync(s => s.SetProperty(am => am.PolicyName, "Removed.Policy"), TestContext.Current.CancellationToken));

    await this.ClearClassCacheAsync();
    Assert.True((await this.Anonymous.GetAsync(news.Url)).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
  }

  [Fact]
  public async Task PublicGetWithPolicyLeadingBack_IsDeniedWithoutLoop()
  {
    (TestClass news, _, _, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET", PlatformusFactory.LoopPolicyName);

    Task<HttpResponseMessage> request = this.Anonymous.GetAsync(news.Url);

    Assert.Same(request, await Task.WhenAny(request, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)));
    Assert.True((await request).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
  }

  [Fact]
  public async Task MethodNotEnabled_AnonymousIsRejectedAndAdminWorks()
  {
    (TestClass news, _, _, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "GET");

    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.PostAsync(news.Url, new { title = "Aliens land in Kyiv" })).StatusCode);
    Assert.Equal(HttpStatusCode.Created, (await (await this.AdminAsync()).PostAsync(news.Url, new { title = "Aliens land in Kyiv" })).StatusCode);
  }

  [Fact]
  public async Task PublicGet_IncludeOfNotPublicClass_Returns403()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass secret = await content.CreateClassAsync("Secret");
    TestClass news = await content.CreateClassAsync("News");

    await content.AddMemberAsync(secret, "title", "singleLinePlainText");
    await content.AddMemberAsync(news, "title", "singleLinePlainText");
    await content.AddMemberAsync(news, "secret", "relation", new { Class = secret.Id });
    await content.EnableApiMethodAsync(news, "GET");

    int secretId = await content.CreateObjectIdAsync(secret, new { title = "Where the aliens live", isPublished = true });

    await content.CreateObjectIdAsync(news, new { title = "Nothing to see here", secret = secretId, isPublished = true });

    JsonArray objects = (await this.Anonymous.GetJsonAsync(news.Url)).AsArray();

    Assert.Equal(secretId, objects[0]!["secret"]!.GetValue<int>());
    Assert.Equal(HttpStatusCode.Forbidden, (await this.Anonymous.GetAsync($"{news.Url}?include=secret")).StatusCode);
  }

  [Fact]
  public async Task PublicPost_Anonymous_CantPublish()
  {
    (TestClass news, _, _, _) = await this.CreateNewsAndSecretAsync();

    await new ContentBuilder(await this.AdminAsync()).EnableApiMethodAsync(news, "POST");

    JsonNode @object = await this.Anonymous.PostJsonAsync(news.Url, new { title = "Cheap tickets to Pluto!!!", isPublished = true });

    // E.g. the comments of a site: the visitors create them, and the editors publish them after a review.
    Assert.False(@object["isPublished"]!.GetValue<bool>());
  }

  [Fact]
  public async Task PublicPut_Anonymous_CantChangeDrafts()
  {
    (TestClass news, _, _, int draftId) = await this.CreateNewsAndSecretAsync();
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());

    await content.EnableApiMethodAsync(news, "GET");
    await content.EnableApiMethodAsync(news, "PUT");

    // An anonymous client can't see the draft, so it can't change it either.
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.PutAsync(news.Url, new { id = draftId, title = "Moon hotel opens next week" })).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.PatchAsync($"{news.Url}/{draftId}", new[] { new { op = "replace", path = "/title", value = "Moon hotel opens next week" } })).StatusCode);
  }

  [Fact]
  public async Task ClassManager_CantDeleteObjectsOfOtherClassesThroughRelations()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass note = await content.CreateClassAsync("Note", isShownInMenu: false);
    TestClass news = await content.CreateClassAsync("News");

    await content.AddMemberAsync(note, "title", "singleLinePlainText");
    await content.AddMemberAsync(news, "title", "singleLinePlainText");
    await content.AddMemberAsync(news, "note", "relation", new { Class = note.Id });

    int noteId = await content.CreateObjectIdAsync(note, new { title = "Check the fuel twice" });
    int newsId = await content.CreateObjectIdAsync(news, new { title = "Launch postponed", note = noteId });
    TestUser user = await this.CreateUserAsync($"Content.{news.Code}.Manage");

    Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PatchAsync($"{news.Url}/{newsId}", new[] { new { op = "replace", path = "/note", value = (int?)null } })).StatusCode);

    // The note is of a class the user can't manage, so it isn't deleted on behalf of the user.
    Assert.True(await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.Object>().AnyAsync(o => o.Id == noteId, TestContext.Current.CancellationToken)));
  }

  // Creates the "news" class with a published object and a draft, and the "secret" class with an object (the ones only
  // the agency staff must see).
  private async Task<(TestClass News, TestClass Secret, int PublishedId, int DraftId)> CreateNewsAndSecretAsync()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass news = await content.CreateClassAsync("News");
    TestClass secret = await content.CreateClassAsync("Secret");

    await content.AddMemberAsync(news, "title", "singleLinePlainText");
    await content.AddMemberAsync(secret, "title", "singleLinePlainText");

    int publishedId = await content.CreateObjectIdAsync(news, new { title = "First tourists reach Mars", isPublished = true });
    int draftId = await content.CreateObjectIdAsync(news, new { title = "Rumors of a Moon hotel" });

    await content.CreateObjectIdAsync(secret, new { title = "Where the aliens live", isPublished = true });
    return (news, secret, publishedId, draftId);
  }

  private async Task ClearClassCacheAsync()
  {
    using IServiceScope scope = this.Factory.Services.CreateScope();

    await scope.ServiceProvider.GetRequiredService<ClassCache>().ClearAsync();
  }

  private static async Task<List<int>> GetIdsAsync(ApiClient client, string url)
  {
    return (await client.GetJsonAsync(url)).AsArray().Select(r => r!["id"]!.GetValue<int>()).ToList();
  }
}
