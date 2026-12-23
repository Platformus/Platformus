// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// The filters, the sorting, the paging, and the fields of the objects API on a known set of tours (see
/// <see cref="QueryTestsFactory"/>).
/// </summary>
public class QueryTests : IntegrationTest<QueryTestsFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public QueryTests(QueryTestsFactory factory) : base(factory)
  {
  }

  [Theory]
  [InlineData("id.in={1}&id.in={3}", "1,3")]
  [InlineData("id.from={3}", "3,4,5")]
  [InlineData("id.notIn={1}&id.notIn={3}", "2,4,5")]
  [InlineData("id.isNull=true", "")]
  [InlineData("id.isNull=false", "1,2,3,4,5")]
  [InlineData("isPublished.equals=false", "4")]
  [InlineData("isPublished.equals=true", "1,2,3,5")]
  [InlineData("created.from=2100-01-01", "")]
  [InlineData("created.to=2100-01-01", "1,2,3,4,5")]
  public Task Filter_ObjectFields(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("flight.equals=MR-1", "1")]
  [InlineData("flight.notEquals=MR-1", "2,3,4,5")]
  [InlineData("flight.in=MR-1&flight.in=MR-5", "1,5")]
  [InlineData("flight.isNull=true", "4")]
  [InlineData("flight.isNull=false", "1,2,3,5")]
  [InlineData("flight.notIn=MR-1&flight.notIn=MR-5", "2,3,4")]
  // The lists are repeated, so a comma is a part of the value.
  [InlineData("flight.in=MR-1,MR-5", "")]
  [InlineData("flight.startsWith=mr-", "1,5")]
  [InlineData("flight.endsWith=_2", "2")]
  public Task Filter_String(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("flight.contains=%25", "3")]
  [InlineData("flight.contains=_", "2")]
  [InlineData("name.contains=camp", "5")]
  public Task Filter_ContainsIsLiteral(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Fact]
  public async Task Filter_ContainsIgnoresCase()
  {
    QueryDataSet dataSet = this.Factory.DataSet;

    // The editors and the visitors search without thinking of the case, whatever the database (its collation) is.
    Assert.Equal(dataSet.Ids("1,5"), await this.GetIdsAsync(dataSet, "name.contains=mars&culture=en"));
    Assert.Equal(dataSet.Ids("1"), await this.GetIdsAsync(dataSet, "name.contains=марс&culture=uk"));
  }

  [Fact]
  public async Task Filter_LocalizableMember_UsesTheCulture()
  {
    QueryDataSet dataSet = this.Factory.DataSet;

    Assert.Equal(dataSet.Ids("2"), await this.GetIdsAsync(dataSet, "name.equals=Венера&culture=uk"));
    Assert.Empty(await this.GetIdsAsync(dataSet, "name.equals=Венера&culture=en"));
  }

  [Theory]
  [InlineData("price.equals=10", "2")]
  [InlineData("price.from=9.99", "1,2,3")]
  [InlineData("price.to=9.99", "1,4,5")]
  [InlineData("price.from=9.98&price.to=10", "1,2,5")]
  [InlineData("price.from=100", "3")]
  [InlineData("price.in=10&price.in=2.5", "2,4")]
  [InlineData("price.notIn=10&price.notIn=2.5", "1,3,5")]
  public Task Filter_Decimal(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("seats.equals=0", "2")]
  [InlineData("seats.from=5", "1,3,5")]
  [InlineData("active.equals=true", "1,4,5")]
  [InlineData("active.equals=false", "2,3")]
  public Task Filter_IntegerAndBoolean(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("launch.from=2026-02-15", "2,3")]
  [InlineData("launch.from=2026-02-15T00:00:00", "2,3")]
  [InlineData("launch.to=2026-01-10", "1,5")]
  [InlineData("launch.in=2026-01-10&launch.in=2026-03-20", "1,3")]
  [InlineData("launch.notIn=2026-01-10", "2,3,4,5")]
  [InlineData("launch.isNull=true", "4")]
  public Task Filter_Date(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("category.equals={Weekends}", "1,2")]
  [InlineData("category.in={Weekends}&category.in={Expeditions}", "1,2,3,5")]
  [InlineData("category.notEquals={Weekends}", "3,4,5")]
  [InlineData("category.isNull=true", "4")]
  [InlineData("category.isNull=false", "1,2,3,5")]
  [InlineData("category.notIn={Weekends}", "3,4,5")]
  [InlineData("tags.notIn={Family}", "1,3,5")]
  [InlineData("tags.equals={Family}", "2,4")]
  [InlineData("tags.in={Zero-G}&tags.in={Family}", "1,2,4,5")]
  [InlineData("tags.isNull=true", "3")]
  public Task Filter_Relation(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("colors.equals=blue", "2,5")]
  [InlineData("colors.in=red&colors.in=green", "1,2")]
  [InlineData("colors.notEquals=blue", "1,3,4")]
  [InlineData("colors.isNull=true", "3,4")]
  [InlineData("colors.isNull=false", "1,2,5")]
  [InlineData("colors.notIn=blue&colors.notIn=green", "1,3,4")]
  [InlineData("colors.startsWith=gr", "2")]
  [InlineData("colors.startsWith=GR", "2")]
  [InlineData("colors.contains=LU", "2,5")]
  [InlineData("colors.endsWith=Ed", "1")]
  [InlineData("color.equals=red", "1,3")]
  [InlineData("color.startsWith=bl", "5")]
  [InlineData("color.notIn=red", "2,4,5")]
  public Task Filter_Choice(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("active.equals=true&price.from=9", "1,5")]
  [InlineData("category.equals={Expeditions}&colors.equals=blue", "5")]
  public Task Filter_Combined(string query, string expected) => this.AssertFilterAsync(query, expected);

  [Theory]
  [InlineData("nope.equals=1", "nope.equals")]
  [InlineData("price.equals=abc", "price.equals")]
  [InlineData("price.wat=1", "price.wat")]
  [InlineData("photo.isNull=true", "photo.isNull")]
  [InlineData("launch.from=yesterday", "launch.from")]

  // A date is a day of the calendar, so it has no time and no offset.
  [InlineData("launch.from=2026-02-15T10:00:00", "launch.from")]
  [InlineData("launch.from=2026-02-15T00:00:00Z", "launch.from")]
  [InlineData("seats.in=1&seats.in=x", "seats.in")]
  [InlineData("launch.in=2026-01-10&launch.in=x", "launch.in")]
  [InlineData("category.from=1", "category.from")]
  public async Task Filter_Invalid_Returns400WithParameter(string query, string errorKey)
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    HttpResponseMessage response = await (await this.AdminAsync()).GetAsync($"{dataSet.Class.Url}?{query}");

    Assert.Equal([errorKey], await GetValidationErrorsAsync(response));
  }

  [Theory]
  [InlineData("id", "1,2,3,4,5")]
  [InlineData("-id", "5,4,3,2,1")]
  [InlineData("created", "1,2,3,4,5")]
  [InlineData("-created", "5,4,3,2,1")]
  [InlineData("price", "4,5,1,2,3")]
  [InlineData("-price", "3,2,1,5,4")]
  [InlineData("seats&seats.isNull=false", "2,3,5,1")]
  [InlineData("color,-price&color.isNull=false", "5,2,3,1")]
  [InlineData("color&sort=-price&color.isNull=false", "5,2,3,1")]
  public async Task Sort_ReturnsExpectedOrder(string sort, string expected)
  {
    QueryDataSet dataSet = this.Factory.DataSet;

    Assert.Equal(dataSet.Ids(expected), await this.GetIdsAsync(dataSet, $"sort={sort}&culture=en"));
  }

  [Fact]
  public async Task Sort_LocalizableMember_UsesTheCulture()
  {
    QueryDataSet dataSet = this.Factory.DataSet;

    // Венера, Марс, Місяць, Табір першопрохідців, Юпітер.
    Assert.Equal(dataSet.Ids("2,1,4,5,3"), await this.GetIdsAsync(dataSet, "sort=name&culture=uk"));
  }

  [Fact]
  public async Task Sort_EmptyValues_AreAtOneEnd()
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    List<int> ids = await this.GetIdsAsync(dataSet, "sort=launch&culture=en");
    int emptyId = dataSet.Ids("4")[0];

    Assert.True(ids[0] == emptyId || ids[^1] == emptyId, string.Join(",", ids));
    Assert.Equal(dataSet.Ids("5,1,2,3"), ids.Where(id => id != emptyId));
  }

  [Theory]
  [InlineData("tags")]
  [InlineData("category")]
  [InlineData("photo")]
  [InlineData("nope")]
  public async Task Sort_NotSortable_Returns400(string sort)
  {
    QueryDataSet dataSet = this.Factory.DataSet;

    Assert.Equal(HttpStatusCode.BadRequest, (await (await this.AdminAsync()).GetAsync($"{dataSet.Class.Url}?sort={sort}")).StatusCode);
  }

  [Fact]
  public async Task Paging_ReturnsPageAndHeaders()
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    HttpResponseMessage response = await (await this.AdminAsync()).GetAsync($"{dataSet.Class.Url}?sort=id&offset=1&limit=2&active.equals=true");
    List<int> ids = (await ApiClient.ReadJsonAsync(response, HttpStatusCode.OK)).AsArray().Select(r => r!["id"]!.GetValue<int>()).ToList();

    Assert.Equal(dataSet.Ids("4,5"), ids);
    Assert.Equal("3", response.Headers.GetValues("Paging-Total-Count").Single());
    Assert.Equal("1", response.Headers.GetValues("Paging-Offset").Single());
    Assert.Equal("2", response.Headers.GetValues("Paging-Limit").Single());
    Assert.Empty(await this.GetIdsAsync(dataSet, "offset=10"));
    Assert.Equal(dataSet.Ids("1,2,3,4,5"), await this.GetIdsAsync(dataSet, "culture=en"));
  }

  [Fact]
  public async Task Paging_LimitIsBounded()
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    ApiClient admin = await this.AdminAsync();

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{dataSet.Class.Url}?limit=-1")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{dataSet.Class.Url}?offset=-1")).StatusCode);

    // A list without a limit would load the whole class, so the limit has a maximum, and it's the default one. The
    // lists of the other resources (e.g. the users) work the same way.
    foreach (string url in new[] { dataSet.Class.Url, "/api/v1/users" })
    {
      HttpResponseMessage noLimit = await admin.GetAsync(url);

      Assert.Equal(HttpStatusCode.OK, noLimit.StatusCode);
      Assert.Equal("1000", noLimit.Headers.GetValues("Paging-Limit").Single());
      Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{url}?limit=1000")).StatusCode);
      Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{url}?limit=1001")).StatusCode);
    }
  }

  [Fact]
  public async Task Fields_ReturnSelectedOnly()
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    ApiClient admin = await this.AdminAsync();
    JsonObject @object = (await admin.GetJsonAsync($"{dataSet.Class.Url}?fields=name,price&culture=en&sort=id"))[0]!.AsObject();
    JsonObject repeated = (await admin.GetJsonAsync($"{dataSet.Class.Url}?fields=name&fields=price&culture=en&sort=id"))[0]!.AsObject();
    JsonObject withInclude = (await admin.GetJsonAsync($"{dataSet.Class.Url}?fields=name&include=category&culture=en&sort=id"))[0]!.AsObject();

    Assert.Equal(["classCode", "id", "name", "price"], @object.Select(p => p.Key).Order(StringComparer.Ordinal));
    Assert.Equal(["classCode", "id", "name", "price"], repeated.Select(p => p.Key).Order(StringComparer.Ordinal));
    Assert.Equal(["category", "classCode", "id", "name"], withInclude.Select(p => p.Key).Order(StringComparer.Ordinal));
    Assert.Equal("Weekends", withInclude["category"]!["title"]!.GetValue<string>());
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync($"{dataSet.Class.Url}?fields=nope")).StatusCode);
  }

  private async Task AssertFilterAsync(string query, string expected)
  {
    QueryDataSet dataSet = this.Factory.DataSet;
    List<int> ids = await this.GetIdsAsync(dataSet, $"{dataSet.Resolve(query)}&culture=en");

    Assert.Equal(dataSet.Ids(expected), ids);
  }

  private async Task<List<int>> GetIdsAsync(QueryDataSet dataSet, string query)
  {
    return (await (await this.AdminAsync()).GetJsonAsync($"{dataSet.Class.Url}?{query}")).AsArray().Select(r => r!["id"]!.GetValue<int>()).ToList();
  }
}
