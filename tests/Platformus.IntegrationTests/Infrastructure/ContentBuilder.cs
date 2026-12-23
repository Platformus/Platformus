// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Platformus.Content.Shared;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Creates the data model and the content through the API as the administrator.
/// </summary>
public class ContentBuilder
{
  private static int counter;
  private readonly ApiClient admin;

  /// <summary>
  /// Creates the builder.
  /// </summary>
  public ContentBuilder(ApiClient admin)
  {
    this.admin = admin;
  }

  /// <summary>
  /// Adds the culture if there is no such one.
  /// </summary>
  public async Task EnsureCultureAsync(string id, string name)
  {
    HttpResponseMessage response = await this.admin.GetAsync($"/api/v1/cultures/{id}");

    if (response.StatusCode == HttpStatusCode.OK) return;

    await this.admin.PostJsonAsync("/api/v1/cultures", new { id, name });
  }

  /// <summary>
  /// Creates a class with a unique code and slug.
  /// </summary>
  public async Task<TestClass> CreateClassAsync(string prefix, bool isShownInMenu = true, bool isSingleton = false)
  {
    int number = Interlocked.Increment(ref counter);
    string code = $"{prefix}{number}";
    string slug = $"{prefix.ToLowerInvariant()}-{number}";
    JsonNode json = await this.admin.PostJsonAsync("/api/v1/classes", new {
      code,
      slug,
      isSingleton,
      name = code,
      pluralName = isSingleton ? null : $"{code}s",
      isShownInMenu
    });

    return new TestClass(json["id"]!.GetValue<int>(), code, slug);
  }

  /// <summary>
  /// Adds a member to the class (the API names it by the code in camel case), the parameters are a JSON object.
  /// </summary>
  public async Task<int> AddMemberAsync(TestClass @class, string code, string memberTypeId, object? parameters = null, bool isLocalizable = false, bool isTitle = false, bool? isFilterable = null)
  {
    JsonNode json = await this.admin.PostJsonAsync("/api/v1/members", new {
      @class = new { id = @class.Id },
      code,
      name = code,
      memberTypeId,
      isLocalizable,
      parameters,
      isTitle,
      isFilterable = isFilterable ?? MemberTypes.IsFilterable(memberTypeId),
      isShownInList = true
    });

    return json["id"]!.GetValue<int>();
  }

  /// <summary>
  /// Enables an API method of the class (GET, POST, PUT, or DELETE), optionally with a policy.
  /// </summary>
  public async Task EnableApiMethodAsync(TestClass @class, string method, string? policyName = null)
  {
    await this.admin.PostJsonAsync("/api/v1/class-api-methods", new { @class = new { id = @class.Id }, method, policyName });
  }

  /// <summary>
  /// Creates the classes of the content tests (and the "uk" culture): the tours with the members of all the types, their
  /// categories, and tags.
  /// </summary>
  public async Task<TestContentModel> CreateContentModelAsync()
  {
    await this.EnsureCultureAsync("uk", "Ukrainian");

    TestClass category = await this.CreateClassAsync("Category", isShownInMenu: true);
    TestClass tag = await this.CreateClassAsync("Tag", isShownInMenu: true);
    TestClass tour = await this.CreateClassAsync("Tour");

    await this.AddMemberAsync(category, "title", "singleLinePlainText", isTitle: true);
    await this.AddMemberAsync(tag, "title", "singleLinePlainText", isTitle: true);
    await this.AddMemberAsync(tour, "title", "singleLinePlainText", new { MaxLength = 50 }, isLocalizable: true, isTitle: true);
    await this.AddMemberAsync(tour, "summary", "multilinePlainText");
    await this.AddMemberAsync(tour, "body", "html", isLocalizable: true);
    await this.AddMemberAsync(tour, "flag", "booleanFlag");
    await this.AddMemberAsync(tour, "count", "integerNumber", new { MinValue = 0, MaxValue = 1000 });
    await this.AddMemberAsync(tour, "price", "decimalNumber");
    await this.AddMemberAsync(tour, "day", "date");
    await this.AddMemberAsync(tour, "moment", "dateTime");
    await this.AddMemberAsync(tour, "image", "image");
    await this.AddMemberAsync(tour, "manual", "file", new { Extensions = "pdf" });
    await this.AddMemberAsync(tour, "category", "relation", new { Class = category.Id });
    await this.AddMemberAsync(tour, "tags", "relation", new { Class = tag.Id, IsMultiple = true, MaxCount = 3 });
    await this.AddMemberAsync(tour, "color", "choice", new { Options = "red\ngreen\nblue" });
    await this.AddMemberAsync(tour, "colors", "choice", new { Options = "red\ngreen\nblue", IsMultiple = true });

    return new TestContentModel(tour, category, tag);
  }

  /// <summary>
  /// Creates an object through the objects API, the response must be 201. Returns its values.
  /// </summary>
  public async Task<JsonNode> CreateObjectAsync(TestClass @class, object values, string culture = "en")
  {
    return await this.admin.PostJsonAsync($"{@class.Url}?culture={culture}", values);
  }

  /// <summary>
  /// Creates an object through the objects API and returns its ID.
  /// </summary>
  public async Task<int> CreateObjectIdAsync(TestClass @class, object values, string culture = "en")
  {
    return (await this.CreateObjectAsync(@class, values, culture))["id"]!.GetValue<int>();
  }

  /// <summary>
  /// Content of a 2x1 PNG image (red and blue pixels).
  /// </summary>
  public static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAAD0lEQVR4nGP4z8DAwPAfAAcAAf9+CLHQAAAAAElFTkSuQmCC");

  /// <summary>
  /// Uploads a file (multipart, as the admin panel does) and returns its JSON.
  /// </summary>
  public async Task<JsonNode> UploadFileAsync(string name, byte[] content, string? folder = null, bool isTemporary = false, bool isPrivate = false)
  {
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new ByteArrayContent(content), "content", name },
      { new StringContent(name), "name" },
      { new StringContent(isTemporary ? "true" : "false"), "isTemporary" },
      { new StringContent(isPrivate ? "true" : "false"), "isPrivate" }
    };

    if (folder != null)
      form.Add(new StringContent(folder), "folder");

    return await ApiClient.ReadJsonAsync(await this.admin.SendAsync(HttpMethod.Post, "/api/v1/files", form), HttpStatusCode.Created);
  }

  /// <summary>
  /// Creates a folder on the top level of the file manager and returns its ID.
  /// </summary>
  public async Task<string> CreateFolderAsync(string name, bool isPrivate = false)
  {
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent(name), "name" },
      { new StringContent(isPrivate ? "true" : "false"), "isPrivate" }
    };

    return (await ApiClient.ReadJsonAsync(await this.admin.SendAsync(HttpMethod.Post, "/api/v1/files", form), HttpStatusCode.Created))["id"]!.GetValue<string>();
  }
}
