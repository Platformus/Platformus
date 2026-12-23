// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// Host of the query tests: creates the tours the tests query once, before the tests of the class start.
/// </summary>
public class QueryTestsFactory : PlatformusFactory, IAsyncLifetime
{
  /// <summary>
  /// The created tours and their categories and tags.
  /// </summary>
  public QueryDataSet DataSet { get; private set; } = null!;

  /// <inheritdoc/>
  public async ValueTask InitializeAsync()
  {
    ContentBuilder content = new ContentBuilder(await this.CreateAdminClientAsync());

    // The tours (1-5) of the data set, the 4th one is a draft:
    //  #  name (en / uk)                         flight  price  seats  active  launch      category     tags
    //  1  Mars / Марс                            MR-1    9.99   10     true    2026-01-10  Weekends     Zero-G
    //  2  Venus / Венера                         vn_2    10     0      false   2026-02-15  Weekends     Zero-G, Family
    //  3  Jupiter / Юпітер                       JP%3    100.5  5      -       2026-03-20  Expeditions  -
    //  4  Moon / Місяць                          -       2.5    -      true    -           -            Family
    //  5  mars base camp / Табір першопрохідців  MR-5    9.98   7      true    2025-12-31  Expeditions  Zero-G
    // Their spacesuit colors (a single and a multiple choice):
    //  #  color  colors
    //  1  red    red
    //  2  green  green, blue
    //  3  red    -
    //  4  -      -
    //  5  blue   blue
    // The flight numbers are odd on purpose ("vn_2", "JP%3"): the "contains" filter must treat "_" and "%" literally.
    await content.EnsureCultureAsync("uk", "Ukrainian");

    TestClass category = await content.CreateClassAsync("Category");
    TestClass tag = await content.CreateClassAsync("Tag");
    TestClass @class = await content.CreateClassAsync("Tour");

    await content.AddMemberAsync(category, "title", "singleLinePlainText");
    await content.AddMemberAsync(tag, "title", "singleLinePlainText");
    await content.AddMemberAsync(@class, "name", "singleLinePlainText", isLocalizable: true, isTitle: true);
    await content.AddMemberAsync(@class, "flight", "singleLinePlainText");
    await content.AddMemberAsync(@class, "price", "decimalNumber");
    await content.AddMemberAsync(@class, "seats", "integerNumber");
    await content.AddMemberAsync(@class, "active", "booleanFlag");
    await content.AddMemberAsync(@class, "launch", "date");
    await content.AddMemberAsync(@class, "photo", "image");
    await content.AddMemberAsync(@class, "category", "relation", new { Class = category.Id });
    await content.AddMemberAsync(@class, "tags", "relation", new { Class = tag.Id, IsMultiple = true });
    await content.AddMemberAsync(@class, "color", "choice", new { Options = "red\ngreen\nblue" });
    await content.AddMemberAsync(@class, "colors", "choice", new { Options = "red\ngreen\nblue", IsMultiple = true });

    int weekends = await content.CreateObjectIdAsync(category, new { title = "Weekends", isPublished = true });
    int expeditions = await content.CreateObjectIdAsync(category, new { title = "Expeditions", isPublished = true });
    int zeroG = await content.CreateObjectIdAsync(tag, new { title = "Zero-G", isPublished = true });
    int family = await content.CreateObjectIdAsync(tag, new { title = "Family", isPublished = true });
    int[] ids = [
      await content.CreateObjectIdAsync(@class, new { name = new { en = "Mars", uk = "Марс" }, flight = "MR-1", price = 9.99m, seats = 10, active = true, launch = "2026-01-10T00:00:00", category = weekends, tags = new[] { zeroG }, color = "red", colors = new[] { "red" }, isPublished = true }, "*"),
      await content.CreateObjectIdAsync(@class, new { name = new { en = "Venus", uk = "Венера" }, flight = "vn_2", price = 10m, seats = 0, active = false, launch = "2026-02-15T00:00:00", category = weekends, tags = new[] { zeroG, family }, color = "green", colors = new[] { "green", "blue" }, isPublished = true }, "*"),
      await content.CreateObjectIdAsync(@class, new { name = new { en = "Jupiter", uk = "Юпітер" }, flight = "JP%3", price = 100.5m, seats = 5, launch = "2026-03-20T00:00:00", category = expeditions, color = "red", isPublished = true }, "*"),
      await content.CreateObjectIdAsync(@class, new { name = new { en = "Moon", uk = "Місяць" }, price = 2.5m, active = true, tags = new[] { family } }, "*"),
      await content.CreateObjectIdAsync(@class, new { name = new { en = "mars base camp", uk = "Табір першопрохідців" }, flight = "MR-5", price = 9.98m, seats = 7, active = true, launch = "2025-12-31T00:00:00", category = expeditions, tags = new[] { zeroG }, color = "blue", colors = new[] { "blue" }, isPublished = true }, "*")
    ];

    this.DataSet = new QueryDataSet(@class, ids, new Dictionary<string, int> { ["Weekends"] = weekends, ["Expeditions"] = expeditions, ["Zero-G"] = zeroG, ["Family"] = family });
  }
}
