using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace App.Tests;

// Starts the application in memory with its own database and folder of the files, they are deleted afterwards.
public class AppFactory : WebApplicationFactory<Program>
{
  private readonly string path = Directory.CreateTempSubdirectory("recipes-").FullName;

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseSetting("ConnectionStrings:Default", $"Data Source={Path.Combine(this.path, "app.db")};Pooling=false");
    builder.UseSetting("FileStorage:RootPath", Path.Combine(this.path, "files"));
    builder.UseSetting("Installation:Administrator:Email", "admin@example.com");
    builder.UseSetting("Installation:Administrator:Password", "Admin-Password-1");
    builder.ConfigureLogging(logging => logging.ClearProviders());
  }

  // Creates a client that is logged in, as the administrator by default.
  public async Task<HttpClient> CreateClientAsync(string email = "admin@example.com", string password = "Admin-Password-1")
  {
    HttpClient client = this.CreateClient();
    HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/access-tokens", new { identifier = email, secret = password });

    response.EnsureSuccessStatusCode();

    AccessToken token = (await response.Content.ReadFromJsonAsync<AccessToken>())!;

    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Id);
    return client;
  }

  public override async ValueTask DisposeAsync()
  {
    await base.DisposeAsync();
    Directory.Delete(this.path, recursive: true);
  }

  private record AccessToken(string Id);
}
