// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Authorization;

/// <summary>
/// The permissions of the API: every endpoint is checked, so a new one without a policy breaks the build.
/// </summary>
public class AuthorizationTests : IntegrationTest
{
  // The endpoints that don't require a login (method and route template).
  private static readonly HashSet<string> AnonymousEndpoints = [
    "POST api/v1/access-tokens",
    "POST api/v1/access-tokens/revoke",
    "POST api/v1/account/password-reset-requests",
    "POST api/v1/account/password-resets",
    "POST api/v1/account/email-changes",
    "POST api/v1/form-submissions",
    "GET api/v1/objects",
    "GET api/v1/installation",
    "POST api/v1/installation"
  ];

  // The endpoints of the logged-in user's own account, they need no permissions.
  private static readonly HashSet<string> AccountEndpoints = [
    "GET api/v1/profile",
    "PUT api/v1/profile",
    "PUT api/v1/account/password",
    "POST api/v1/account/email-change-requests"
  ];

  /// <summary>
  /// Creates the tests.
  /// </summary>
  public AuthorizationTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task EveryEndpoint_Anonymous_Returns401()
  {
    List<string> failures = [];

    foreach ((string method, string template) in this.GetApiEndpoints())
    {
      if (AnonymousEndpoints.Contains($"{method} {template}")) continue;

      HttpResponseMessage response = await this.SendAsync(this.Anonymous, method, template);

      if (response.StatusCode != HttpStatusCode.Unauthorized)
        failures.Add($"{method} {template}: {(int)response.StatusCode}");
    }

    Assert.Empty(failures);
  }

  [Fact]
  public async Task EveryEndpoint_UserWithoutPermissions_Returns403()
  {
    TestUser user = await this.CreateUserAsync();
    List<string> failures = [];

    foreach ((string method, string template) in this.GetApiEndpoints())
    {
      string endpoint = $"{method} {template}";

      if (AnonymousEndpoints.Contains(endpoint) || AccountEndpoints.Contains(endpoint)) continue;

      HttpResponseMessage response = await this.SendAsync(user.Client, method, template);

      if (response.StatusCode != HttpStatusCode.Forbidden)
        failures.Add($"{endpoint}: {(int)response.StatusCode}");
    }

    Assert.Empty(failures);
  }

  [Theory]
  [InlineData("Files.View", "GET", "/api/v1/files", true)]
  [InlineData("Files.View", "PUT", "/api/v1/files", false)]
  [InlineData("Files.View", "DELETE", "/api/v1/files/999999", false)]
  [InlineData("Files.Manage", "DELETE", "/api/v1/files/999999", true)]
  [InlineData("Files.Manage", "GET", "/api/v1/users", false)]
  [InlineData("Access.View", "GET", "/api/v1/users", true)]
  [InlineData("Access.View", "POST", "/api/v1/roles", false)]
  [InlineData("Access.View", "DELETE", "/api/v1/users/999999", false)]
  [InlineData("Access.Manage", "POST", "/api/v1/roles", true)]
  [InlineData("Access.Manage", "GET", "/api/v1/configurations", false)]
  [InlineData("Configuration.View", "GET", "/api/v1/configurations", true)]
  [InlineData("Configuration.View", "POST", "/api/v1/cultures", false)]
  [InlineData("Configuration.Manage", "POST", "/api/v1/cultures", true)]
  [InlineData("Configuration.Manage", "GET", "/api/v1/menus", false)]
  [InlineData("DataModel.View", "GET", "/api/v1/classes", true)]
  [InlineData("DataModel.View", "POST", "/api/v1/classes", false)]
  [InlineData("DataModel.View", "GET", "/api/v1/data-model/export", true)]
  [InlineData("DataModel.View", "POST", "/api/v1/data-model/import", false)]
  [InlineData("DataModel.Manage", "POST", "/api/v1/classes", true)]
  [InlineData("DataModel.Manage", "GET", "/api/v1/menu-items", false)]
  [InlineData("Content.View", "GET", "/api/v1/menus", true)]
  [InlineData("Content.View", "POST", "/api/v1/menus", false)]
  [InlineData("Content.Manage", "POST", "/api/v1/menus", true)]
  [InlineData("Content.Manage", "GET", "/api/v1/users", false)]
  [InlineData("Content.Manage", "GET", "/api/v1/files", false)]
  [InlineData("DataModel.Manage", "GET", "/api/v1/files", false)]
  public async Task Permission_AllowsOnlyItsSectionAndMethods(string permission, string method, string url, bool isAllowed)
  {
    TestUser user = await this.CreateUserAsync(permission);
    HttpResponseMessage response = await user.Client.SendAsync(new HttpMethod(method), url, method is "GET" or "DELETE" ? null : new { });

    if (isAllowed)
      Assert.True(response.StatusCode is not HttpStatusCode.Unauthorized and not HttpStatusCode.Forbidden, $"{method} {url}: {(int)response.StatusCode}");

    else Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
  }

  [Fact]
  public async Task ContentManager_GetsWhatObjectFormsNeedButNotMore()
  {
    TestUser user = await this.CreateUserAsync("Content.Manage");
    Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/v1/classes")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/v1/members")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/v1/cultures")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync("/api/v1/classes", new { })).StatusCode);

    // The files need their own permissions (see Permission_AllowsOnlyItsSectionAndMethods).
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.GetAsync("/api/v1/files")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await user.Client.PostAsync("/api/v1/cultures", new { })).StatusCode);
  }

  [Fact]
  public async Task RemovedPermission_WorksUntilRefreshAndNotAfter()
  {
    ApiClient admin = await this.AdminAsync();
    TestUser user = await this.CreateUserAsync("Files.View");
    int roleId = await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.UserRole>().Where(ur => ur.UserId == user.Id).Select(ur => ur.RoleId).FirstAsync(TestContext.Current.CancellationToken));
    int permissionId = await this.GetPermissionIdAsync(admin, "Files.View");

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/role-permissions/{roleId}/{permissionId}")).StatusCode);

    // The permissions are in the access token, so it works until it expires (15 minutes by default).
    Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/v1/files")).StatusCode);

    string accessToken = (await ApiClient.ReadJsonAsync(await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken }), HttpStatusCode.OK))["id"]!.GetValue<string>();

    Assert.Equal(HttpStatusCode.Forbidden, (await this.Anonymous.WithToken(accessToken).GetAsync("/api/v1/files")).StatusCode);
  }

  [Fact]
  public async Task ClassPermissions_FollowTheClass()
  {
    ApiClient admin = await this.AdminAsync();
    TestClass @class = await new ContentBuilder(admin).CreateClassAsync("Planet");

    Assert.Equal(2, await this.CountPermissionsAsync($"Content.{@class.Code}."));

    TestUser user = await this.CreateUserAsync($"Content.{@class.Code}.View");
    // Pluto was a planet once.
    string newCode = "Dwarf" + @class.Code;
    HttpResponseMessage response = await admin.PutAsync("/api/v1/classes", new { id = @class.Id, code = newCode, slug = @class.Slug, name = "Dwarf planet", pluralName = "Dwarf planets", isShownInMenu = true });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(0, await this.CountPermissionsAsync($"Content.{@class.Code}."));
    Assert.Equal(2, await this.CountPermissionsAsync($"Content.{newCode}."));

    // The role keeps the permission of the renamed class.
    Tokens tokens = await this.LoginAsync(user.Email, user.Password);

    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.WithToken(tokens.AccessToken).GetAsync(@class.Url)).StatusCode);
  }

  // Returns the API endpoints as (method, route template) pairs.
  private IEnumerable<(string Method, string Template)> GetApiEndpoints()
  {
    return this.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
      .OfType<RouteEndpoint>()
      .Where(e => e.RoutePattern.RawText?.TrimStart('/').StartsWith("api/", StringComparison.Ordinal) == true)
      .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(m => (m, e.RoutePattern.RawText!.TrimStart('/'))))
      .Distinct()
      .OrderBy(e => e.Item2)
      .ToList();
  }

  // Sends a request to the endpoint, replacing the route parameters (e.g. "{id:int}") with "1" (or a class slug).
  private Task<HttpResponseMessage> SendAsync(ApiClient client, string method, string template)
  {
    string url = "/" + Regex.Replace(template, "\\{\\*?\\*?([a-zA-Z]+)[^}]*\\}", m => m.Groups[1].Value == "slug" ? "no-such-class" : "1");

    if (method == "PATCH")
      return client.PatchAsync(url, Array.Empty<object>());

    // The files are uploaded as forms.
    if (method == "POST" && template == "api/v1/files")
      return client.SendAsync(HttpMethod.Post, url, new MultipartFormDataContent { { new StringContent("folder"), "name" } });

    return client.SendAsync(new HttpMethod(method), url, method is "GET" or "DELETE" ? null : new { });
  }

  private Task<int> CountPermissionsAsync(string prefix)
  {
    return this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.Permission>().CountAsync(p => p.Code.StartsWith(prefix), TestContext.Current.CancellationToken));
  }
}
