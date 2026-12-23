using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using App.Import;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace App.Tests;

public class BlogTests : IClassFixture<AppFactory>
{
  private readonly AppFactory factory;

  public BlogTests(AppFactory factory)
  {
    this.factory = factory;
  }

  [Fact]
  public async Task PostsAreImportedFoundAndCommented()
  {
    HttpClient admin = await this.factory.CreateClientAsync();
    HttpClient visitor = this.factory.CreateClient();

    // The data model and the posts.
    StringContent dataModel = new StringContent(await File.ReadAllTextAsync(GetPath("data-model.json")), null, "application/json");

    (await admin.PostAsync("/api/v1/data-model/import", dataModel)).EnsureSuccessStatusCode();
    await this.ImportAsync();
    await this.ImportAsync();

    JsonElement posts = await admin.GetFromJsonAsync<JsonElement>("/api/v1/objects/posts?sort=url");

    Assert.Equal(2, posts.GetArrayLength());
    Assert.Equal("first-flight.png", posts[0].GetProperty("cover").GetProperty("name").GetString());

    // The search.
    string results = await visitor.GetStringAsync("/search?query=landing");

    Assert.Contains("The landing", results);
    Assert.DoesNotContain("First flight", results);

    // The comments.
    await CreateFormAsync(admin);

    HttpResponseMessage page = await visitor.GetAsync("/blog/first-flight");

    Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    Assert.Contains("name=\"_origin\"", await page.Content.ReadAsStringAsync());

    (await visitor.PostAsync("/form-submissions", new FormUrlEncodedContent(new Dictionary<string, string> {
      ["_form"] = "Comment",
      ["_origin"] = "/blog/first-flight",
      ["Name"] = "Neil",
      ["Text"] = "One small step"
    }))).EnsureSuccessStatusCode();

    JsonElement comments = await admin.GetFromJsonAsync<JsonElement>("/api/v1/objects/comments");

    Assert.Equal(1, comments.GetArrayLength());
    Assert.Equal(posts[0].GetProperty("id").GetInt32(), comments[0].GetProperty("post").GetInt32());
    Assert.False(comments[0].GetProperty("isPublished").GetBoolean());
  }

  private async Task ImportAsync()
  {
    using IServiceScope scope = this.factory.Services.CreateScope();

    await scope.ServiceProvider.GetRequiredService<PostImporter>().ImportAsync(GetPath("posts.json"));
  }

  private static async Task CreateFormAsync(HttpClient admin)
  {
    JsonElement form = await CreateAsync(admin, "forms", new { name = "Comment", code = "Comment" });
    object reference = new { id = form.GetProperty("id").GetInt32() };

    await CreateAsync(admin, "fields", new { form = reference, code = "Name", fieldType = new { id = "textBox" }, isRequired = true, position = 1 });
    await CreateAsync(admin, "fields", new { form = reference, code = "Text", fieldType = new { id = "textArea" }, isRequired = true, position = 2 });
    await CreateAsync(admin, "form-handlers", new { form = reference, cSharpClassName = "App.Comments.CommentFormHandler", position = 1 });
  }

  private static async Task<JsonElement> CreateAsync(HttpClient admin, string path, object value)
  {
    HttpResponseMessage response = await admin.PostAsJsonAsync($"/api/v1/{path}", value);

    Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    return await response.Content.ReadFromJsonAsync<JsonElement>();
  }

  // The content files of the application are next to its assembly.
  private static string GetPath(string name) => Path.Combine(AppContext.BaseDirectory, name);
}
