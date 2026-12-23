// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Caching;

/// <summary>
/// The cache of the responses, the events, and the webhooks.
/// </summary>
public class CacheAndEventTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public CacheAndEventTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task SecondRequest_IsServedFromCacheWithSameETag()
  {
    ApiClient admin = await this.AdminAsync();

    await admin.PostJsonAsync("/api/v1/menus", new { code = Unique("Menu"), name = "Destinations" });

    string url = $"/api/v1/menus?sort=id&code.notEquals={Guid.NewGuid():N}";
    HttpResponseMessage first = await admin.GetAsync(url);

    this.Factory.SqlCommands.Reset();

    HttpResponseMessage second = await admin.GetAsync(url);

    Assert.Equal(0, this.Factory.SqlCommands.Count);
    Assert.Equal(first.Headers.ETag, second.Headers.ETag);
    Assert.Equal(first.Headers.GetValues("Paging-Total-Count").Single(), second.Headers.GetValues("Paging-Total-Count").Single());
    Assert.Equal(await first.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  // The user can be authenticated by a cookie (it isn't in the Vary header), so the shared caches (e.g. a CDN) don't
  // keep the responses of the authenticated users (e.g. with the drafts), the cached ones too.
  [Fact]
  public async Task AuthenticatedResponses_AreNotKeptBySharedCaches()
  {
    ApiClient admin = await this.AdminAsync();
    string url = $"/api/v1/menus?code.notEquals={Guid.NewGuid():N}";
    HttpResponseMessage first = await admin.GetAsync(url);
    HttpResponseMessage second = await admin.GetAsync(url);

    Assert.True(first.Headers.CacheControl!.Private && first.Headers.CacheControl.NoCache);
    Assert.True(second.Headers.CacheControl!.Private && second.Headers.CacheControl.NoCache);
  }

  [Fact]
  public async Task CurrentETag_Returns304()
  {
    ApiClient admin = await this.AdminAsync();
    string url = $"/api/v1/menus?code.notEquals={Guid.NewGuid():N}";
    HttpResponseMessage first = await admin.GetAsync(url);
    HttpResponseMessage second = await admin.GetAsync(url, new Dictionary<string, string> { ["If-None-Match"] = first.Headers.ETag!.ToString() });

    Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    Assert.Empty(await second.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task ChangesThroughApiAndServices_InvalidateCache()
  {
    ApiClient admin = await this.AdminAsync();
    string url = "/api/v1/menus?sort=id";
    int countBefore = (await admin.GetJsonAsync(url)).AsArray().Count;

    await admin.PostJsonAsync("/api/v1/menus", new { code = Unique("Api"), name = "Through API" });
    Assert.Equal(countBefore + 1, (await admin.GetJsonAsync(url)).AsArray().Count);

    using (IServiceScope scope = this.Factory.Services.CreateScope())
      await scope.ServiceProvider.GetRequiredService<IService<int, Menu, MenuFilter>>().CreateAsync(new Menu { Name = "Through service", Code = Unique("Service"), MaxDepth = 1 }, TestContext.Current.CancellationToken);

    Assert.Equal(countBefore + 2, (await admin.GetJsonAsync(url)).AsArray().Count);
  }

  [Fact]
  public async Task ChangeWithoutContentEvents_KeepsCache()
  {
    ApiClient admin = await this.AdminAsync();
    string url = $"/api/v1/menus?sort=id&code.notEquals={Guid.NewGuid():N}";

    await admin.GetAsync(url);

    // A role isn't in the content (its service doesn't publish the events), so it doesn't clear the cache.
    await admin.PostJsonAsync("/api/v1/roles", new { code = Unique("Astronomer"), name = "Astronomers" });

    this.Factory.SqlCommands.Reset();

    await admin.GetAsync(url);

    Assert.Equal(0, this.Factory.SqlCommands.Count);
  }

  [Fact]
  public async Task DraftsCachedForManager_AreNeverServedToAnonymous()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Cached");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.EnableApiMethodAsync(@class, "GET");

    int publishedId = await content.CreateObjectIdAsync(@class, new { title = "Liftoff", isPublished = true });

    await content.CreateObjectIdAsync(@class, new { title = "Countdown" });

    string url = $"{@class.Url}?culture=en";

    Assert.Equal(2, (await admin.GetJsonAsync(url)).AsArray().Count);
    Assert.Equal([publishedId], (await this.Anonymous.GetJsonAsync(url)).AsArray().Select(r => r!["id"]!.GetValue<int>()));
    Assert.Equal(2, (await admin.GetJsonAsync(url)).AsArray().Count);
  }

  [Fact]
  public async Task ResponseOfClassWithPolicy_IsNotCached()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Private");
    Dictionary<string, string> headers = new Dictionary<string, string> { ["X-Test-Key"] = "let-me-in" };

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.EnableApiMethodAsync(@class, "GET", PlatformusFactory.TestPolicyName);
    await content.CreateObjectIdAsync(@class, new { title = "Liftoff", isPublished = true });
    await this.Anonymous.GetAsync(@class.Url, headers);
    this.Factory.SqlCommands.Reset();

    HttpResponseMessage second = await this.Anonymous.GetAsync(@class.Url, headers);
    HttpResponseMessage withoutKey = await this.Anonymous.GetAsync(@class.Url);

    Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    Assert.True(this.Factory.SqlCommands.Count > 0);
    Assert.True(withoutKey.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
  }

  [Fact]
  public async Task ErrorResponses_AreNotCached()
  {
    ApiClient admin = await this.AdminAsync();

    await admin.GetAsync("/api/v1/menus/999999");
    this.Factory.SqlCommands.Reset();

    HttpResponseMessage second = await admin.GetAsync("/api/v1/menus/999999");

    Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    Assert.True(this.Factory.SqlCommands.Count > 0);
  }

  [Fact]
  public async Task Changes_PublishEventsWithModels()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Evented");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    this.Factory.Events.Clear();

    int id = await content.CreateObjectIdAsync(@class, new { title = "Comet spotted" });

    await admin.PatchAsync($"{@class.Url}/{id}", new[] { new { op = "replace", path = "/title", value = "Comet confirmed" } });
    await admin.DeleteAsync($"{@class.Url}/{id}");
    await admin.PostJsonAsync("/api/v1/menus", new { code = Unique("Menu"), name = "Destinations" });
    await admin.PostJsonAsync("/api/v1/forms", new { code = Unique("Form"), name = "Book a seat" });

    List<IEvent> events = this.Factory.Events.All.ToList();

    Assert.Equal(["Object.Created", "Object.Edited", "Object.Deleted", "Menu.Created", "Form.Created"], events.Select(e => e.Name));
    Assert.All(events.Take(3), e => Assert.Equal(id, ((IModelEvent<Content.Domain.Models.Object>)e).Model.Id));
  }

  [Fact]
  public async Task DataModelAndFileChanges_PublishEvents()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);

    this.Factory.Events.Clear();

    TestClass @class = await content.CreateClassAsync("Observatory");
    int memberId = await content.AddMemberAsync(@class, "title", "singleLinePlainText");

    await content.EnableApiMethodAsync(@class, "GET");

    string fileId = (await content.UploadFileAsync("comet.png", ContentBuilder.Png))["id"]!.GetValue<string>();

    await admin.PutAsync("/api/v1/files", new { id = fileId, name = "comet.png", localizedFiles = new[] { new { culture = new { id = "en" }, alt = "A comet over the observatory" } } });
    await admin.DeleteAsync($"/api/v1/members/{memberId}");
    await admin.DeleteAsync($"/api/v1/class-api-methods/{@class.Id}/GET");
    await admin.DeleteAsync($"/api/v1/classes/{@class.Id}");
    await admin.DeleteAsync($"/api/v1/files/{fileId}");

    // The changes made by the code (e.g. a seeder or an import) clear the caches the same way.
    List<string> names = this.Factory.Events.All.Select(e => e.Name).ToList();

    Assert.All(
      ["Class.Created", "Member.Created", "ClassApiMethod.Created", "File.Created", "File.Edited", "Member.Deleted", "ClassApiMethod.Deleted", "Class.Deleted", "File.Deleted"],
      name => Assert.Contains(name, names)
    );
  }

  [Fact]
  public async Task Event_IsHandledWithApplicationStoppingToken()
  {
    using IServiceScope scope = this.Factory.Services.CreateScope();
    CancellationToken received = default;

    // The changes are saved already, so the event isn't canceled with the request (e.g. a client that disconnects).
    await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(ct => {
      received = ct;
      return Task.FromResult<IEvent?>(null);
    });

    Assert.Equal(scope.ServiceProvider.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping, received);
  }

  [Fact]
  public async Task FailingHandler_DoesntBreakRequestOrOtherHandlers()
  {
    ApiClient admin = await this.AdminAsync();

    this.Factory.Events.Clear();
    this.Factory.Events.IsThrowing = true;

    try
    {
      HttpResponseMessage response = await admin.PostAsync("/api/v1/menus", new { code = Unique("Menu"), name = "Destinations" });

      Assert.Equal(HttpStatusCode.Created, response.StatusCode);
      Assert.Equal(["Menu.Created"], this.Factory.Events.Names);
    }

    finally
    {
      this.Factory.Events.IsThrowing = false;
    }
  }

  [Fact]
  public async Task Webhook_GetsSignedEvent()
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("Hooked");
    int countBefore = this.Factory.Webhooks.All.Count;

    await admin.PostJsonAsync("/api/v1/menus", new { code, name = "Hooked" });

    WebhookRequest request = (await this.Factory.Webhooks.WaitForAsync(countBefore + 1, TimeSpan.FromSeconds(10))).Last(r => r.Body.Contains(code, StringComparison.Ordinal));
    string expectedSignature = "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(PlatformusFactory.WebhookSecret), Encoding.UTF8.GetBytes(request.Body)));
    JsonNode body = JsonNode.Parse(request.Body)!;

    Assert.Equal(new Uri(PlatformusFactory.WebhookUrl), request.Url);
    Assert.Equal(expectedSignature, request.Headers["X-Platformus-Signature"]);
    Assert.Equal("Menu.Created", request.Headers["X-Platformus-Event-Name"]);
    Assert.Equal("Menu.Created", body["name"]!.GetValue<string>());
    Assert.Equal(code, body["data"]!["code"]!.GetValue<string>());
  }

  [Fact]
  public async Task Webhook_FailedDelivery_IsRetried()
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("Retried");

    this.Factory.Webhooks.RespondWith(500);
    await admin.PostJsonAsync("/api/v1/menus", new { code, name = "Retried" });

    // The request is repeated in a second (see the settings of the factory).
    IReadOnlyList<WebhookRequest> requests = await this.WaitForRequestsAsync(code, 2, TimeSpan.FromSeconds(10));

    Assert.Equal(2, requests.Count);
    Assert.Equal(requests[0].Body, requests[1].Body);
  }

  private async Task<IReadOnlyList<WebhookRequest>> WaitForRequestsAsync(string code, int count, TimeSpan timeout)
  {
    DateTime deadline = DateTime.UtcNow + timeout;
    List<WebhookRequest> requests = [];

    while (DateTime.UtcNow < deadline)
    {
      requests = this.Factory.Webhooks.All.Where(r => r.Body.Contains(code, StringComparison.Ordinal)).ToList();

      if (requests.Count >= count) break;

      await Task.Delay(200, TestContext.Current.CancellationToken);
    }

    return requests;
  }
}
