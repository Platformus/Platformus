// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Modules;

/// <summary>
/// The changes of the data model and its export and import.
/// </summary>
public class DataModelTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public DataModelTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task NewMemberAndRenamedCode_WorkAtOnce()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Changing");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");

    // The objects API caches the class here, so the changes of its members must reach the cache.
    int id = await content.CreateObjectIdAsync(@class, new { title = "Venus" });
    int memberId = await content.AddMemberAsync(@class, "subtitle", "singleLinePlainText");

    Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsync($"{@class.Url}/{id}", new[] { new { op = "replace", path = "/subtitle", value = "The hottest planet" } })).StatusCode);

    HttpResponseMessage renameResponse = await admin.PutAsync("/api/v1/members", new {
      id = memberId,
      @class = new { id = @class.Id },
      code = "lead",
      name = "Lead",
      memberTypeId = "singleLinePlainText"
    });

    JsonNode @object = await admin.GetJsonAsync($"{@class.Url}/{id}");

    Assert.Equal(HttpStatusCode.NoContent, renameResponse.StatusCode);
    Assert.Equal("The hottest planet", @object["lead"]!.GetValue<string>());
    Assert.Null(@object["subtitle"]);
  }

  [Fact]
  public async Task SecondTitleAndDeletedMember_KeepClassConsistent()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Titled");
    int firstId = await content.AddMemberAsync(@class, "name", "singleLinePlainText", isTitle: true);
    int secondId = await content.AddMemberAsync(@class, "heading", "singleLinePlainText", isTitle: true);
    int id = await content.CreateObjectIdAsync(@class, new { name = "Saturn", heading = "The ringed giant" });

    Assert.Equal([secondId], await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.Member>().Where(m => m.ClassId == @class.Id && m.IsTitle).Select(m => m.Id).ToListAsync(TestContext.Current.CancellationToken)));
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/members/{firstId}")).StatusCode);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.Property>().AnyAsync(p => p.MemberId == firstId, TestContext.Current.CancellationToken)));

    JsonObject @object = (await admin.GetJsonAsync($"{@class.Url}/{id}")).AsObject();

    Assert.False(@object.ContainsKey("name"));
    Assert.Equal("The ringed giant", @object["heading"]!.GetValue<string>());
  }

  // The values are stored by the type, so it can't be changed.
  [Fact]
  public async Task Member_Type_CantBeChanged()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Typed");
    int memberId = await content.AddMemberAsync(@class, "mass", "singleLinePlainText");
    HttpResponseMessage response = await admin.PutAsync("/api/v1/members", new {
      id = memberId,
      @class = new { id = @class.Id },
      code = "mass",
      name = "Mass",
      memberTypeId = "decimalNumber"
    });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    Assert.Equal("singleLinePlainText", (await admin.GetJsonAsync($"/api/v1/members/{memberId}"))["memberTypeId"]!.GetValue<string>());
  }

  // The parameters are a JSON object in the API (not a string with JSON), so one of them can be patched.
  [Fact]
  public async Task Member_Parameters_AreObjectThatCanBePatched()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Parameterized");
    int memberId = await content.AddMemberAsync(@class, "name", "singleLinePlainText", new { isRequired = true, maxLength = 64 });
    HttpResponseMessage response = await admin.PatchAsync($"/api/v1/members/{memberId}", new[] { new { op = "replace", path = "/parameters/maxLength", value = 32 } });
    JsonNode parameters = (await admin.GetJsonAsync($"/api/v1/members/{memberId}"))["parameters"]!;

    Assert.True(response.IsSuccessStatusCode, $"The patch gave {(int)response.StatusCode}.");
    Assert.Equal(JsonValueKind.Object, parameters.GetValueKind());
    Assert.True(parameters["isRequired"]!.GetValue<bool>());
    Assert.Equal(32, parameters["maxLength"]!.GetValue<int>());
  }

  // A flag the type doesn't support is rejected rather than ignored, so the client knows it wasn't applied.
  [Theory]
  [InlineData("decimalNumber", true, false)]
  [InlineData("html", false, true)]
  public async Task Member_UnsupportedFlag_IsRejected(string memberTypeId, bool isTitle, bool isFilterable)
  {
    ApiClient admin = await this.AdminAsync();
    TestClass @class = await new ContentBuilder(admin).CreateClassAsync("Flagged");
    HttpResponseMessage response = await admin.PostAsync("/api/v1/members", new {
      @class = new { id = @class.Id },
      code = "orbit",
      name = "Orbit",
      memberTypeId,
      isTitle,
      isFilterable
    });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
  }

  [Fact]
  public async Task ExportThenImport_OnAnotherServer_RecreatesSameModel()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass category = await content.CreateClassAsync("Category");
    TestClass article = await content.CreateClassAsync("Article");

    await content.AddMemberAsync(category, "title", "singleLinePlainText", isTitle: true);
    await content.AddMemberAsync(article, "title", "singleLinePlainText", new { IsRequired = true, MaxLength = 100 }, isLocalizable: true, isTitle: true);
    await content.AddMemberAsync(article, "category", "relation", new { Class = category.Id });
    await content.EnableApiMethodAsync(article, "GET");

    JsonNode exported = await admin.GetJsonAsync($"/api/v1/data-model/export?classids={article.Id}");

    // The related class is exported too, so the file can be imported on its own.
    Assert.Equal(new[] { category.Code, article.Code }.Order(StringComparer.Ordinal), exported["classes"]!.AsArray().Select(c => c!["code"]!.GetValue<string>()).Order(StringComparer.Ordinal));

    await using PlatformusFactory otherServer = new PlatformusFactory();
    ApiClient otherAdmin = otherServer.CreateApiClient();
    string token = (await ApiClient.ReadJsonAsync(await otherAdmin.PostAsync("/api/v1/access-tokens", new { identifier = PlatformusFactory.AdminEmail, secret = PlatformusFactory.AdminPassword }), HttpStatusCode.OK))["id"]!.GetValue<string>();

    otherAdmin = otherAdmin.WithToken(token);

    JsonNode plan = await ApiClient.ReadJsonAsync(await otherAdmin.PostAsync("/api/v1/data-model/import", exported.ToJsonString()), HttpStatusCode.OK);
    JsonNode reexported = await otherAdmin.GetJsonAsync("/api/v1/data-model/export");

    Assert.All(plan["classes"]!.AsArray(), c => Assert.Equal("create", c!["action"]!.GetValue<string>()));
    Assert.Equal(Normalize(exported), Normalize(reexported));
  }

  [Fact]
  public async Task Plan_ChangesNothingAndImportOnlyAdds()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass existing = await content.CreateClassAsync("Existing");

    await content.AddMemberAsync(existing, "title", "singleLinePlainText");

    JsonObject dataModel = (await admin.GetJsonAsync($"/api/v1/data-model/export?classids={existing.Id}")).AsObject();
    JsonObject existingClass = dataModel["classes"]![0]!.AsObject();
    string newCode = Unique("Added");

    // The existing class is changed in the file, and a new class is added.
    existingClass["pluralName"] = "Exoplanets";
    dataModel["classes"]!.AsArray().Add(JsonNode.Parse($"{{\"code\":\"{newCode}\",\"slug\":\"{newCode.ToLowerInvariant()}\",\"name\":\"Comet\",\"pluralName\":\"Comets\",\"members\":[]}}"));

    int classesBefore = await this.CountClassesAsync();
    JsonNode plan = await ApiClient.ReadJsonAsync(await admin.PostAsync("/api/v1/data-model/import/plan", dataModel.ToJsonString()), HttpStatusCode.OK);

    Assert.Equal(classesBefore, await this.CountClassesAsync());
    Assert.Equal(["skipDifferent", "create"], plan["classes"]!.AsArray().Select(c => c!["action"]!.GetValue<string>()));

    await ApiClient.ReadJsonAsync(await admin.PostAsync("/api/v1/data-model/import", dataModel.ToJsonString()), HttpStatusCode.OK);

    Assert.Equal(classesBefore + 1, await this.CountClassesAsync());
    Assert.NotEqual("Exoplanets", (await admin.GetJsonAsync($"/api/v1/classes/{existing.Id}"))["pluralName"]!.GetValue<string>());
  }

  [Theory]
  [InlineData("{\"code\":\"orbit\",\"name\":\"Orbit\",\"memberType\":\"wormhole\"}")]
  [InlineData("{\"code\":\"orbit-period\",\"name\":\"Orbit\",\"memberType\":\"singleLinePlainText\"}")]
  [InlineData("{\"code\":\"orbit\",\"name\":\"Orbit\",\"memberType\":\"html\",\"isFilterable\":true}")]
  public async Task Import_InvalidLastClass_CreatesNothing(string invalidMember)
  {
    ApiClient admin = await this.AdminAsync();
    string validCode = Unique("Valid");
    string invalidCode = Unique("Invalid");
    string dataModel = $"{{\"format\":\"platformus-data-model\",\"version\":1,\"classes\":[" +
      $"{{\"code\":\"{validCode}\",\"slug\":\"{validCode.ToLowerInvariant()}\",\"name\":\"Comet\",\"pluralName\":\"Comets\",\"members\":[]}}," +
      $"{{\"code\":\"{invalidCode}\",\"slug\":\"{invalidCode.ToLowerInvariant()}\",\"name\":\"Asteroid\",\"pluralName\":\"Asteroids\",\"members\":[{invalidMember}]}}]}}";

    int classesBefore = await this.CountClassesAsync();
    HttpResponseMessage response = await admin.PostAsync("/api/v1/data-model/import", dataModel);

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    Assert.Equal(classesBefore, await this.CountClassesAsync());
  }

  private Task<int> CountClassesAsync()
  {
    return this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.Class>().CountAsync(TestContext.Current.CancellationToken));
  }

  // The classes of the data model sorted by the codes (the order of the export can differ between the servers).
  private static string Normalize(JsonNode dataModel)
  {
    JsonObject copy = JsonNode.Parse(dataModel.ToJsonString())!.AsObject();
    JsonArray classes = new JsonArray([.. copy["classes"]!.AsArray().OrderBy(c => c!["code"]!.GetValue<string>(), StringComparer.Ordinal).Select(c => c!.DeepClone())]);

    copy["classes"] = classes;
    return copy.ToJsonString();
  }
}
