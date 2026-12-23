// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.Signing;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Authentication;

/// <summary>
/// The access tokens, the refresh tokens, and the API keys.
/// </summary>
public class AuthenticationTests : IntegrationTest
{
  // The header the apps in the browsers send with the cookies.
  private static readonly Dictionary<string, string> RequestedWith = new Dictionary<string, string> { ["X-Requested-With"] = "XMLHttpRequest" };

  /// <summary>
  /// Creates the tests.
  /// </summary>
  public AuthenticationTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Login_ValidCredentials_ReturnsTokensThatWork()
  {
    TestUser user = await this.CreateUserAsync();
    JsonNode profile = await user.Client.GetJsonAsync("/api/v1/profile");

    Assert.False(string.IsNullOrEmpty(user.Tokens.RefreshToken));
    Assert.Equal(user.Email, profile["email"]!.GetValue<string>());
  }

  [Fact]
  public async Task Login_EmailWithOtherCaseAndSpaces_Succeeds()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage response = await this.Anonymous.PostAsync("/api/v1/access-tokens", new { identifier = $"  {user.Email.ToUpperInvariant()} ", secret = user.Password });

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
  }

  [Fact]
  public async Task Login_WrongPasswordAndUnknownEmail_LookTheSame()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage wrongPassword = await this.Anonymous.PostAsync("/api/v1/access-tokens", new { identifier = user.Email, secret = "Wrong-Password-1" });
    HttpResponseMessage unknownEmail = await this.Anonymous.PostAsync("/api/v1/access-tokens", new { identifier = "alien@platformus.test", secret = "Wrong-Password-1" });
    JsonNode wrongPasswordJson = await ApiClient.ReadJsonAsync(wrongPassword, HttpStatusCode.BadRequest);
    JsonNode unknownEmailJson = await ApiClient.ReadJsonAsync(unknownEmail, HttpStatusCode.BadRequest);

    Assert.Equal(wrongPasswordJson["errors"]!.ToJsonString(), unknownEmailJson["errors"]!.ToJsonString());
  }

  [Fact]
  public async Task Request_ExpiredAccessToken_Returns401()
  {
    TestUser user = await this.CreateUserAsync();
    string validToken = CreateToken(user.Id, DateTime.UtcNow.AddMinutes(5), CreateKey(PlatformusFactory.ServerKey));
    string expiredToken = CreateToken(user.Id, DateTime.UtcNow.AddMinutes(-5), CreateKey(PlatformusFactory.ServerKey));
    HttpResponseMessage validResponse = await this.Anonymous.WithToken(validToken).GetAsync("/api/v1/profile");
    HttpResponseMessage expiredResponse = await this.Anonymous.WithToken(expiredToken).GetAsync("/api/v1/profile");

    // The valid token proves that the tokens are built correctly, so the expired one fails because it's expired.
    Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
    Assert.Equal(HttpStatusCode.Unauthorized, expiredResponse.StatusCode);
    Assert.Contains(expiredResponse.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
  }

  [Fact]
  public async Task Request_ForgedOrBrokenToken_Returns401()
  {
    TestUser user = await this.CreateUserAsync();
    string[] parts = user.Tokens.AccessToken.Split('.');
    string payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1])).Replace($"\"sub\":\"{user.Id}\"", "\"sub\":\"1\"");
    string tamperedToken = $"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}";
    string unsignedToken = $"{Base64UrlEncoder.Encode("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{parts[1]}.";
    string otherKeyToken = CreateToken(user.Id, DateTime.UtcNow.AddMinutes(5), CreateKey("another-server-key-0123456789-abcdefghijklmnopqrstuvwxyz"));
    string serverKeyToken = CreateToken(user.Id, DateTime.UtcNow.AddMinutes(5), new SymmetricSecurityKey(Encoding.UTF8.GetBytes(PlatformusFactory.ServerKey)));
    string otherIssuerToken = CreateToken(user.Id, DateTime.UtcNow.AddMinutes(5), CreateKey(PlatformusFactory.ServerKey), issuer: "Someone.Else");

    foreach (string token in new[] { tamperedToken, unsignedToken, otherKeyToken, serverKeyToken, otherIssuerToken, "garbage", "a.b.c" })
    {
      HttpResponseMessage response = await this.Anonymous.WithToken(token).GetAsync("/api/v1/profile");

      Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"The token '{token}' gave {(int)response.StatusCode}.");
    }

    HttpResponseMessage basicResponse = await this.Anonymous.GetAsync("/api/v1/profile", new Dictionary<string, string> { ["Authorization"] = "Basic YWRtaW46YWRtaW4=" });

    Assert.Equal(HttpStatusCode.Unauthorized, basicResponse.StatusCode);
  }

  [Fact]
  public async Task Refresh_ValidToken_ReturnsNewPairAndMarksOldOneUsed()
  {
    TestUser user = await this.CreateUserAsync();
    Tokens tokens = await this.RefreshAsync(user.Tokens.RefreshToken);
    string oldId = Hash(user.Tokens.RefreshToken);

    Assert.NotEqual(user.Tokens.RefreshToken, tokens.RefreshToken);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.WithToken(tokens.AccessToken).GetAsync("/api/v1/profile")).StatusCode);
    await this.Factory.WithDbAsync(async db => {
      Core.Data.Entities.RefreshToken? old = await db.Set<Core.Data.Entities.RefreshToken>().FirstOrDefaultAsync(rt => rt.Id == oldId, TestContext.Current.CancellationToken);

      Assert.NotNull(old?.Used);

      // The tokens are stored as hashes only.
      Assert.False(await db.Set<Core.Data.Entities.RefreshToken>().AnyAsync(rt => rt.Id == user.Tokens.RefreshToken || rt.Id == tokens.RefreshToken, TestContext.Current.CancellationToken));
    });
  }

  [Fact]
  public async Task Refresh_ExpiredToken_Returns400AndExpiredTokensAreCleanedOnLogin()
  {
    TestUser user = await this.CreateUserAsync();
    string id = Hash(user.Tokens.RefreshToken);

    await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.RefreshToken>().Where(rt => rt.Id == id).ExecuteUpdateAsync(s => s.SetProperty(rt => rt.Created, DateTime.UtcNow.AddDays(-31)), TestContext.Current.CancellationToken));

    HttpResponseMessage response = await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    await this.LoginAsync(user.Email, user.Password);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.RefreshToken>().AnyAsync(rt => rt.Id == id, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Refresh_ConcurrentRequestsWithSameToken_BothSucceed()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage[] responses = await Task.WhenAll(
      this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken }),
      this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken })
    );

    // E.g. two browser tabs refresh at the same time: it's not a theft, so the sessions stay.
    Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
    Assert.True(await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.RefreshToken>().AnyAsync(rt => rt.UserId == user.Id && rt.Used == null, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Refresh_ReusedTokenAfterInterval_RevokesAllTokensOfUser()
  {
    TestUser user = await this.CreateUserAsync();
    Tokens otherSession = await this.LoginAsync(user.Email, user.Password);
    Tokens newTokens = await this.RefreshAsync(user.Tokens.RefreshToken);
    string id = Hash(user.Tokens.RefreshToken);

    await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.RefreshToken>().Where(rt => rt.Id == id).ExecuteUpdateAsync(s => s.SetProperty(rt => rt.Used, DateTime.UtcNow.AddMinutes(-1)), TestContext.Current.CancellationToken));

    HttpResponseMessage reuseResponse = await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken });

    Assert.Equal(HttpStatusCode.BadRequest, reuseResponse.StatusCode);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.RefreshToken>().AnyAsync(rt => rt.UserId == user.Id, TestContext.Current.CancellationToken)));
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = newTokens.RefreshToken })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = otherSession.RefreshToken })).StatusCode);
  }

  [Fact]
  public async Task Revoke_RevokesOnlyThatSession()
  {
    TestUser user = await this.CreateUserAsync();
    Tokens otherSession = await this.LoginAsync(user.Email, user.Password);
    HttpResponseMessage revokeResponse = await this.Anonymous.PostAsync("/api/v1/access-tokens/revoke", new { refreshToken = user.Tokens.RefreshToken });

    Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken })).StatusCode);
    await this.RefreshAsync(otherSession.RefreshToken);
  }

  [Fact]
  public async Task Cookies_LoginRefreshAndLogout_KeepTokensOutOfResponses()
  {
    TestUser user = await this.CreateUserAsync();
    ApiClient browser = this.Factory.CreateBrowserClient();
    HttpResponseMessage login = await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password }, RequestedWith);
    string[] cookies = login.Headers.GetValues("Set-Cookie").ToArray();

    Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
    Assert.Contains(cookies, c => c.StartsWith("platformus-access-token=", StringComparison.Ordinal) && c.Contains("; path=/api;", StringComparison.Ordinal) && c.Contains("; secure", StringComparison.Ordinal) && c.Contains("; samesite=strict", StringComparison.Ordinal) && c.Contains("; httponly", StringComparison.Ordinal));
    Assert.Contains(cookies, c => c.StartsWith("platformus-refresh-token=", StringComparison.Ordinal) && c.Contains("; path=/api/v1/access-tokens;", StringComparison.Ordinal) && c.Contains("; secure", StringComparison.Ordinal) && c.Contains("; httponly", StringComparison.Ordinal));
    Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/profile", RequestedWith)).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { }, RequestedWith)).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/v1/access-tokens/revoke?usecookies=true", new { }, RequestedWith)).StatusCode);
    Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/profile", RequestedWith)).StatusCode);
  }

  // The request can come over HTTP behind a proxy that terminates HTTPS, the cookies are secure anyway.
  [Fact]
  public async Task Cookies_OverHttp_AreSecure()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage login = await this.Factory.CreateApiClient().PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password }, RequestedWith);

    Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
    Assert.All(login.Headers.GetValues("Set-Cookie"), c => Assert.Contains("; secure", c, StringComparison.Ordinal));
  }

  [Fact]
  public async Task Cookies_WithoutHeader_AreNotUsed()
  {
    TestUser user = await this.CreateUserAsync();
    ApiClient browser = this.Factory.CreateBrowserClient();

    // Another site can't add the header without the permission of CORS, so the cookies don't work without it (CSRF).
    Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password }, RequestedWith)).StatusCode);
    Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/profile")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { })).StatusCode);
  }

  [Fact]
  public async Task Cookies_WrongPasswordWithRefreshCookie_Returns400()
  {
    TestUser user = await this.CreateUserAsync();
    ApiClient browser = this.Factory.CreateBrowserClient();

    await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password }, RequestedWith);

    Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = "Wrong-Password-1" }, RequestedWith)).StatusCode);
  }

  [Fact]
  public async Task Profile_ReturnsRolesAndPermissionsOfUser()
  {
    TestUser user = await this.CreateUserAsync("Files.View");
    JsonNode profile = await user.Client.GetJsonAsync("/api/v1/profile");

    Assert.StartsWith("Crew", Assert.Single(profile["roles"]!.AsArray())!.GetValue<string>(), StringComparison.Ordinal);
    Assert.Equal(["Files.View"], profile["permissions"]!.AsArray().Select(p => p!.GetValue<string>()));
  }

  [Fact]
  public async Task ApiKey_IsShownOnceAndGivesPermissionsOfItsUser()
  {
    TestUser user = await this.CreateUserAsync("Files.View");
    (int credentialId, string key) = await this.CreateApiKeyAsync(user.Id);
    JsonNode credential = await (await this.AdminAsync()).GetJsonAsync($"/api/v1/credentials/{credentialId}");
    ApiClient client = this.Anonymous.WithToken(key);

    Assert.StartsWith("pfk_", key);
    Assert.Null(credential["secret"]);
    Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/files")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/users")).StatusCode);
    Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/v1/files/1")).StatusCode);
  }

  [Fact]
  public async Task ApiKey_DeletedOrChanged_Returns401()
  {
    TestUser user = await this.CreateUserAsync("Files.View");
    (int credentialId, string key) = await this.CreateApiKeyAsync(user.Id);
    string changedKey = key[..^1] + (key[^1] == '0' ? '1' : '0');

    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.WithToken(changedKey).GetAsync("/api/v1/files")).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await (await this.AdminAsync()).DeleteAsync($"/api/v1/credentials/{credentialId}")).StatusCode);
    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.WithToken(key).GetAsync("/api/v1/files")).StatusCode);
  }

  [Fact]
  public async Task ApiKey_CantBeChanged()
  {
    ApiClient admin = await this.AdminAsync();
    TestUser user = await this.CreateUserAsync();
    (int credentialId, string key) = await this.CreateApiKeyAsync(user.Id);
    HttpResponseMessage putResponse = await admin.PutAsync("/api/v1/credentials", new { id = credentialId, user = new { id = user.Id }, credentialType = new { id = "apiKey" }, identifier = "0123456789abcdef", secret = "open-the-pod-bay-doors" });
    HttpResponseMessage toApiKeyResponse = await admin.PutAsync("/api/v1/credentials", new { id = user.CredentialId, user = new { id = user.Id }, credentialType = new { id = "apiKey" }, identifier = user.Email });

    Assert.Equal(HttpStatusCode.BadRequest, putResponse.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, toApiKeyResponse.StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.WithToken(key).GetAsync("/api/v1/profile")).StatusCode);
    await this.LoginAsync(user.Email, user.Password);
  }

  [Fact]
  public async Task Credential_WithoutPasswordOrWithShortOne_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    TestUser user = await this.CreateUserAsync();

    foreach (string? secret in new[] { null, "", "1234567" })
      Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/credentials", new { user = new { id = user.Id }, credentialType = new { id = "emailAndPassword" }, identifier = $"{Unique("captain")}@spacetravel.test", secret })).StatusCode);

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/v1/credentials", new { id = user.CredentialId, user = new { id = user.Id }, credentialType = new { id = "emailAndPassword" }, identifier = user.Email, secret = "1234567" })).StatusCode);
    await this.LoginAsync(user.Email, user.Password);
  }

  // PUT changes a credential (without the password it's kept), so there is no PATCH.
  [Fact]
  public async Task CredentialPatch_Returns405()
  {
    ApiClient admin = await this.AdminAsync();
    TestUser user = await this.CreateUserAsync();

    Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.PatchAsync($"/api/v1/credentials/{user.CredentialId}", new[] { new { op = "replace", path = "/secret", value = "To-Infinity-And-Beyond-1" } })).StatusCode);
    await this.LoginAsync(user.Email, user.Password);
  }

  [Fact]
  public async Task Secrets_AreNeverReturnedNorFiltered()
  {
    ApiClient admin = await this.AdminAsync();
    TestUser user = await this.CreateUserAsync();

    await this.CreateApiKeyAsync(user.Id);

    foreach (string url in new[] { "/api/v1/credentials", $"/api/v1/credentials/{user.CredentialId}", "/api/v1/users?include=credentials", $"/api/v1/users/{user.Id}?include=credentials" })
    {
      JsonNode json = await admin.GetJsonAsync(url);

      Assert.DoesNotContain("PBKDF2", json.ToJsonString());
      Assert.False(HasValue(json, "secret"), $"{url} returns a secret.");
    }

    // A filter by the secret would let to guess the hashes, so there is no such filter.
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/v1/credentials?secret.startsWith=PBKDF2")).StatusCode);
  }

  private async Task<Tokens> RefreshAsync(string refreshToken)
  {
    JsonNode json = await ApiClient.ReadJsonAsync(await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken }), HttpStatusCode.OK);

    return new Tokens(json["id"]!.GetValue<string>(), json["refreshToken"]!.GetValue<string>());
  }

  private async Task<(int CredentialId, string Key)> CreateApiKeyAsync(int userId)
  {
    JsonNode json = await (await this.AdminAsync()).PostJsonAsync("/api/v1/credentials", new { user = new { id = userId }, credentialType = new { id = "apiKey" } });

    return (json["id"]!.GetValue<int>(), json["secret"]!.GetValue<string>());
  }

  private static string CreateToken(int userId, DateTime expires, SecurityKey key, string issuer = PlatformusFactory.TokenIssuer)
  {
    SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor {
      Issuer = issuer,
      Audience = PlatformusFactory.TokenIssuer,
      Subject = new ClaimsIdentity([new Claim("sub", userId.ToString(System.Globalization.CultureInfo.InvariantCulture)), new Claim(ClaimTypes.Name, "Astronaut")]),
      NotBefore = expires.AddMinutes(-30),
      IssuedAt = expires.AddMinutes(-30),
      Expires = expires,
      SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
    };

    return new JsonWebTokenHandler().CreateToken(descriptor);
  }

  // Creates the key the server signs the access tokens with, derived from the server key.
  private static SecurityKey CreateKey(string serverKey)
  {
    return AccessTokenGenerator.CreateSecurityKey(new Signer(Options.Create(new AccessTokenGeneratorOptions { ServerKey = serverKey }), TimeProvider.System));
  }

  // Whether the JSON has a property with the name and a non-null value at any depth.
  private static bool HasValue(JsonNode? node, string name)
  {
    return node switch {
      JsonObject jsonObject => jsonObject.Any(p => (string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase) && p.Value != null) || HasValue(p.Value, name)),
      JsonArray jsonArray => jsonArray.Any(i => HasValue(i, name)),
      _ => false
    };
  }

  // The refresh tokens are stored as the SHA-256 hashes.
  private static string Hash(string refreshToken)
  {
    return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
  }
}
