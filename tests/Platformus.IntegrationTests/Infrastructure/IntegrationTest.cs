// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Base of the integration tests: the test class gets its own host and database (see <see cref="PlatformusFactory"/>),
/// the tests of a class run one by one and share them, so they create their data with unique codes. The data is of
/// a space travel agency site: the tours to the planets, the launches, the crew members (the users), and so on.
/// </summary>
public abstract class IntegrationTest : IntegrationTest<PlatformusFactory>
{
  /// <summary>
  /// Creates the test.
  /// </summary>
  protected IntegrationTest(PlatformusFactory factory) : base(factory)
  {
  }
}

/// <summary>
/// Base of the integration tests whose host is a <see cref="PlatformusFactory"/> descendant (e.g. one that prepares
/// the data shared by the tests of the class).
/// </summary>
public abstract class IntegrationTest<TFactory> : IClassFixture<TFactory> where TFactory : PlatformusFactory
{
  private static int counter;

  /// <summary>
  /// Host of the test class.
  /// </summary>
  protected TFactory Factory { get; }

  /// <summary>
  /// Client without credentials.
  /// </summary>
  protected ApiClient Anonymous { get; }

  /// <summary>
  /// Creates the test.
  /// </summary>
  protected IntegrationTest(TFactory factory)
  {
    this.Factory = factory;
    this.Anonymous = factory.CreateApiClient();
  }

  /// <summary>
  /// Logs in by the email and the password, the login must be successful.
  /// </summary>
  protected async Task<Tokens> LoginAsync(string email, string password)
  {
    JsonNode json = await ApiClient.ReadJsonAsync(await this.Anonymous.PostAsync("/api/v1/access-tokens", new { identifier = email, secret = password }), HttpStatusCode.OK);

    return new Tokens(json["id"]!.GetValue<string>(), json["refreshToken"]!.GetValue<string>());
  }

  /// <summary>
  /// Returns a client logged in as the administrator (it has all the permissions).
  /// </summary>
  protected Task<ApiClient> AdminAsync()
  {
    return this.Factory.CreateAdminClientAsync();
  }

  /// <summary>
  /// Creates a user (an astronaut) with a role (a crew) that has the permissions (by their codes) and logs in as the
  /// user.
  /// </summary>
  protected async Task<TestUser> CreateUserAsync(params string[] permissionCodes)
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("astronaut");
    string email = $"{code}@platformus.test";
    string password = "Ready-For-Liftoff-1";
    int roleId = (await admin.PostJsonAsync("/api/v1/roles", new { code = Unique("Crew"), name = code }))["id"]!.GetValue<int>();

    foreach (string permissionCode in permissionCodes)
    {
      int permissionId = await this.GetPermissionIdAsync(admin, permissionCode);

      await admin.PostJsonAsync("/api/v1/role-permissions", new { role = new { id = roleId }, permission = new { id = permissionId } });
    }

    int userId = (await admin.PostJsonAsync("/api/v1/users", new { name = code }))["id"]!.GetValue<int>();
    int credentialId = (await admin.PostJsonAsync("/api/v1/credentials", new {
      user = new { id = userId },
      credentialType = new { id = "emailAndPassword" },
      identifier = email,
      secret = password
    }))["id"]!.GetValue<int>();

    await admin.PostJsonAsync("/api/v1/user-roles", new { user = new { id = userId }, role = new { id = roleId } });

    Tokens tokens = await this.LoginAsync(email, password);

    return new TestUser(userId, credentialId, email, password, tokens, this.Anonymous.WithToken(tokens.AccessToken));
  }

  /// <summary>
  /// Returns the ID of a permission by its code.
  /// </summary>
  protected async Task<int> GetPermissionIdAsync(ApiClient admin, string code)
  {
    JsonArray permissions = (await admin.GetJsonAsync($"/api/v1/permissions?code.equals={Uri.EscapeDataString(code)}")).AsArray();

    Assert.True(permissions.Count == 1, $"There is no permission '{code}'.");
    return permissions[0]!["id"]!.GetValue<int>();
  }

  /// <summary>
  /// Returns a unique code with the prefix (e.g. "astronaut12").
  /// </summary>
  protected static string Unique(string prefix)
  {
    return $"{prefix}{Interlocked.Increment(ref counter)}";
  }

  /// <summary>
  /// Returns the codes of the validation errors of a response (the keys of "errors"), which must be 400.
  /// </summary>
  protected static async Task<IReadOnlyList<string>> GetValidationErrorsAsync(HttpResponseMessage response)
  {
    JsonNode json = await ApiClient.ReadJsonAsync(response, HttpStatusCode.BadRequest);

    return json["errors"]?.AsObject().Select(e => e.Key).ToList() ?? [];
  }
}
