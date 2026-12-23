// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Installation;

/// <summary>
/// The installation and the checks of the configuration on the start. Each test starts its own hosts.
/// </summary>
public class InstallationTests
{
  [Fact]
  public async Task Start_EmptyDatabaseWithAdministratorInConfiguration_CreatesAdministrator()
  {
    await using PlatformusFactory factory = new PlatformusFactory();
    ApiClient client = factory.CreateApiClient();
    HttpResponseMessage loginResponse = await client.PostAsync("/api/v1/access-tokens", new { identifier = PlatformusFactory.AdminEmail, secret = PlatformusFactory.AdminPassword });
    JsonNode state = await client.GetJsonAsync("/api/v1/installation");

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    Assert.True(state["isInstalled"]!.GetValue<bool>());
    Assert.Equal(1, await factory.WithDbAsync(db => db.Set<Core.Data.Entities.UserRole>().CountAsync(ur => ur.RoleId == Core.Shared.Roles.AdministratorId, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Restart_AndConcurrentInstallation_DontCreateSecondAdministrator()
  {
    // A database without users: its host has no administrator in the configuration.
    await using PlatformusFactory empty = PlatformusFactory.Create(settings => {
      settings["Installation:Administrator:Email"] = null;
      settings["Installation:Administrator:Password"] = null;
    });

    empty.CreateApiClient();

    // Two hosts (e.g. two servers) install the app on this database at the same time, then the app is restarted and
    // asked to install it again.
    await using PlatformusFactory first = PlatformusFactory.Create(settings => settings["ConnectionStrings:Default"] = empty.ConnectionString);
    await using PlatformusFactory second = PlatformusFactory.Create(settings => settings["ConnectionStrings:Default"] = empty.ConnectionString);

    await Task.WhenAll(Task.Run(first.CreateApiClient, TestContext.Current.CancellationToken), Task.Run(second.CreateApiClient, TestContext.Current.CancellationToken));

    await using PlatformusFactory restarted = PlatformusFactory.Create(settings => settings["ConnectionStrings:Default"] = empty.ConnectionString);
    ApiClient client = restarted.CreateApiClient();

    await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.PostAsync("/api/v1/installation", null)));
    Assert.Equal(1, await restarted.WithDbAsync(db => db.Set<Core.Data.Entities.User>().CountAsync(TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Start_EmptyDatabaseWithoutAdministrator_IsNotInstalled()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => {
      settings["Installation:Administrator:Email"] = null;
      settings["Installation:Administrator:Password"] = null;
    });

    ApiClient client = factory.CreateApiClient();
    JsonNode state = await client.GetJsonAsync("/api/v1/installation");
    JsonNode installation = await ApiClient.ReadJsonAsync(await client.PostAsync("/api/v1/installation", null), HttpStatusCode.OK);

    Assert.False(state["isInstalled"]!.GetValue<bool>());
    Assert.False(installation["isInstalled"]!.GetValue<bool>());
    Assert.Equal(0, await factory.WithDbAsync(db => db.Set<Core.Data.Entities.User>().CountAsync(TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Start_WeakAdministratorPassword_DoesntCreateAdministrator()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => settings["Installation:Administrator:Password"] = "123456");

    factory.CreateApiClient();

    // The password is shorter than the minimum the API requires for the other users (8 characters).
    Assert.Equal(0, await factory.WithDbAsync(db => db.Set<Core.Data.Entities.User>().CountAsync(TestContext.Current.CancellationToken)));
  }

  [Theory]
  [InlineData("short-key")]
  [InlineData("<MUST_BE_REPLACED>")]
  public void Start_WeakServerKey_Fails(string serverKey)
  {
    // A short key (e.g. the placeholder of the sample configuration) can't sign the tokens (HMAC-SHA256 needs 32
    // bytes), so the app must not start with it instead of failing on the first login.
    using PlatformusFactory factory = PlatformusFactory.Create(settings => settings["AccessTokenGenerator:ServerKey"] = serverKey);

    Assert.ThrowsAny<Exception>(() => factory.CreateApiClient());
  }
}
