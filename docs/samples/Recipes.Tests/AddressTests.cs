using System.Net;
using System.Net.Http.Json;
using App.Api.Dto;
using Xunit;

namespace App.Tests;

public class AddressTests : IClassFixture<AppFactory>
{
  private const string Password = "Password-1";

  private readonly AppFactory factory;

  public AddressTests(AppFactory factory)
  {
    this.factory = factory;
  }

  [Fact]
  public async Task CustomersGetOnlyTheirOwnAddresses()
  {
    HttpClient neil = await this.RegisterAsync("neil@example.com");
    HttpClient buzz = await this.RegisterAsync("buzz@example.com");
    HttpResponseMessage response = await neil.PostAsJsonAsync("/api/v1/addresses", new { city = "Wapakoneta", street = "500 S Apollo Dr" });

    Assert.Equal(HttpStatusCode.Created, response.StatusCode);

    string url = response.Headers.Location!.ToString();
    Address address = (await response.Content.ReadFromJsonAsync<Address>())!;

    Assert.Single((await neil.GetFromJsonAsync<Address[]>("/api/v1/addresses"))!);
    Assert.Empty((await buzz.GetFromJsonAsync<Address[]>("/api/v1/addresses"))!);
    Assert.Equal(HttpStatusCode.NotFound, (await buzz.GetAsync(url)).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await buzz.PutAsJsonAsync("/api/v1/addresses", address)).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await PatchCityAsync(buzz, url)).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await buzz.DeleteAsync(url)).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await PatchCityAsync(neil, url)).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await neil.DeleteAsync(url)).StatusCode);
  }

  [Fact]
  public async Task AnonymousUsersGetNothing()
  {
    Assert.Equal(HttpStatusCode.Unauthorized, (await this.factory.CreateClient().GetAsync("/api/v1/addresses")).StatusCode);
  }

  [Fact]
  public async Task AnEmailIsRegisteredOnce()
  {
    await this.RegisterAsync("michael@example.com");

    HttpResponseMessage response = await this.PostRegistrationAsync("Michael@Example.com");

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    Assert.Contains("The email is already used.", await response.Content.ReadAsStringAsync());
  }

  private static Task<HttpResponseMessage> PatchCityAsync(HttpClient client, string url)
  {
    string patch = """[{ "op": "replace", "path": "/city", "value": "Houston" }]""";

    return client.PatchAsync(url, new StringContent(patch, null, "application/json-patch+json"));
  }

  private async Task<HttpClient> RegisterAsync(string email)
  {
    (await this.PostRegistrationAsync(email)).EnsureSuccessStatusCode();
    return await this.factory.CreateClientAsync(email, Password);
  }

  private Task<HttpResponseMessage> PostRegistrationAsync(string email)
  {
    return this.factory.CreateClient().PostAsJsonAsync("/api/v1/registration", new { name = "Customer", email, password = Password });
  }
}
