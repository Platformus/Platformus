// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Modules;

/// <summary>
/// The code-first entities of an app (the test Product) through the standard API of Magicalizer, and the OpenAPI
/// document.
/// </summary>
public class CodeFirstTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public CodeFirstTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Crud_ValidProduct_WorksEndToEnd()
  {
    ApiClient admin = await this.AdminAsync();
    HttpResponseMessage createResponse = await admin.PostAsync("/api/v1/products", new { name = "Space helmet", price = 25.5m });
    JsonNode created = await ApiClient.ReadJsonAsync(createResponse, HttpStatusCode.Created);
    int id = created["id"]!.GetValue<int>();

    Assert.EndsWith($"/api/v1/products/{id}", createResponse.Headers.Location!.ToString());
    Assert.Equal("Space helmet", (await admin.GetJsonAsync($"/api/v1/products/{id}"))["name"]!.GetValue<string>());
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/products", new { id, name = "Space helmet with a sun visor", price = 30m })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsync($"/api/v1/products/{id}", new[] { new { op = "replace", path = "/price", value = 35m } })).StatusCode);

    JsonNode edited = await admin.GetJsonAsync($"/api/v1/products/{id}");

    Assert.Equal("Space helmet with a sun visor", edited["name"]!.GetValue<string>());
    Assert.Equal(35m, edited["price"]!.GetValue<decimal>());
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/products/{id}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/v1/products/{id}")).StatusCode);
  }

  [Fact]
  public async Task Validation_ReturnsErrorsByProperty()
  {
    ApiClient admin = await this.AdminAsync();

    Assert.Contains("Name", await GetValidationErrorsAsync(await admin.PostAsync("/api/v1/products", new { price = 1 })), StringComparer.OrdinalIgnoreCase);
    Assert.Contains("Price", await GetValidationErrorsAsync(await admin.PostAsync("/api/v1/products", new { name = "Ray gun", price = -1 })), StringComparer.OrdinalIgnoreCase);
    Assert.Contains("Id", await GetValidationErrorsAsync(await admin.PutAsync("/api/v1/roles", new { code = "NoId", name = "No ID" })), StringComparer.OrdinalIgnoreCase);
  }

  [Fact]
  public async Task Uniqueness_OnCreateAndEdit()
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("Unique");
    int id = (await admin.PostJsonAsync("/api/v1/roles", new { code, name = code }))["id"]!.GetValue<int>();

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/roles", new { code, name = "Ground control" })).StatusCode);

    // A role isn't a duplicate of itself.
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/roles", new { id, code, name = "Mission control" })).StatusCode);
  }

  [Fact]
  public async Task Filters_FromQueryString_ReturnMatchingProducts()
  {
    ApiClient admin = await this.AdminAsync();
    string prefix = Unique("Filter");
    int cheap = await this.CreateProductAsync(admin, $"{prefix} pocket telescope", 5m);
    int expensive = await this.CreateProductAsync(admin, $"{prefix} observatory telescope", 500m);
    int other = await this.CreateProductAsync(admin, $"{prefix} star map", 50m);

    Assert.Equal([cheap, expensive], await GetIdsAsync(admin, $"/api/v1/products?id.in={cheap}&id.in={expensive}&id.in={other}&name.contains=telescope&sort=id"));
    Assert.Equal([cheap, other], await GetIdsAsync(admin, $"/api/v1/products?name.contains={prefix}&price.to=50&sort=id"));
    Assert.Equal([expensive], await GetIdsAsync(admin, $"/api/v1/products?id.in={cheap}&id.in={expensive}&price.from=100"));
    Assert.Equal([cheap, expensive, other], await GetIdsAsync(admin, $"/api/v1/products?name.contains={prefix}&imageId.isNull=true&sort=id"));
  }

  [Fact]
  public async Task GetAll_SortPagingAndInclude_ReturnExpectedPage()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string prefix = Unique("Sort");
    string imageId = (await content.UploadFileAsync("moon-rock.png", ContentBuilder.Png, Unique("products")))["id"]!.GetValue<string>();
    int first = await this.CreateProductAsync(admin, $"{prefix} freeze-dried ice cream", 3m);
    int second = await this.CreateProductAsync(admin, $"{prefix} moon rock", 1m, imageId);
    int third = await this.CreateProductAsync(admin, $"{prefix} glow-in-the-dark stars", 2m);
    HttpResponseMessage response = await admin.GetAsync($"/api/v1/products?name.contains={prefix}&sort=-price&offset=1&limit=1&include=image");
    JsonArray page = (await ApiClient.ReadJsonAsync(response, HttpStatusCode.OK)).AsArray();

    Assert.Equal([second, third, first], await GetIdsAsync(admin, $"/api/v1/products?name.contains={prefix}&sort=price"));
    Assert.Equal(third, page.Single()!["id"]!.GetValue<int>());
    Assert.Equal("3", response.Headers.GetValues("Paging-Total-Count").Single());
    Assert.Equal("image/png", (await admin.GetJsonAsync($"/api/v1/products/{second}?include=image"))["image"]!["contentType"]!.GetValue<string>());
  }

  [Theory]
  [InlineData("/api/v1/products?sort=nope")]
  [InlineData("/api/v1/products?include=nope")]
  [InlineData("/api/v1/products?include=image.nope")]
  public async Task InvalidQuery_Returns400(string url)
  {
    Assert.Equal(HttpStatusCode.BadRequest, (await (await this.AdminAsync()).GetAsync(url)).StatusCode);
  }

  [Theory]
  [InlineData("/api/v1/products?price.from=abc")]
  [InlineData("/api/v1/products?id.in=1,2")]
  public async Task InvalidFilterValue_Returns400(string url)
  {
    // An invalid value isn't ignored, as the response would have the objects the client didn't ask for (or none of
    // them).
    Assert.Equal(HttpStatusCode.BadRequest, (await (await this.AdminAsync()).GetAsync(url)).StatusCode);
  }

  [Fact]
  public async Task InvalidPatch_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    int id = await this.CreateProductAsync(admin, Unique("Patch"), 1m);

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsync($"/api/v1/products/{id}", new[] { new { op = "replace", path = "/nope", value = 1 } })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PatchAsync($"/api/v1/products/{id}", new[] { new { op = "replace", path = "/price", value = -5 } })).StatusCode);
  }

  [Fact]
  public async Task OpenApi_DescribesEntitiesAndClassesWithPublicApi()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Spaceport");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText");
    await content.AddMemberAsync(@class, "price", "decimalNumber");
    await content.EnableApiMethodAsync(@class, "GET");

    JsonNode document = await this.Anonymous.GetJsonAsync("/openapi/v1.json");
    JsonObject paths = document["paths"]!.AsObject();
    string json = document.ToJsonString();

    Assert.StartsWith("3.", document["openapi"]!.GetValue<string>());
    Assert.Contains(paths, p => p.Key.StartsWith("/api/v1/products", StringComparison.Ordinal));
    Assert.Contains(paths, p => p.Key.Contains(@class.Slug, StringComparison.Ordinal));
    Assert.Contains("price.from", json);

    // The objects are replaced on the list path and patched on the item one, as the entities.
    Assert.NotNull(paths[$"/api/v1/objects/{@class.Slug}"]!["put"]);
    Assert.NotNull(paths[$"/api/v1/objects/{@class.Slug}/{{id}}"]!["patch"]);
    Assert.Null(paths[$"/api/v1/objects/{@class.Slug}/{{id}}"]!["put"]);
  }

  private async Task<int> CreateProductAsync(ApiClient admin, string name, decimal price, string? imageId = null)
  {
    return (await admin.PostJsonAsync("/api/v1/products", new { name, price, imageId }))["id"]!.GetValue<int>();
  }

  private static async Task<List<int>> GetIdsAsync(ApiClient client, string url)
  {
    return (await client.GetJsonAsync(url)).AsArray().Select(r => r!["id"]!.GetValue<int>()).ToList();
  }
}
