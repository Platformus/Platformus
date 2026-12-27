// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Email;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Database;

/// <summary>
/// The schema, the seed data, the cascades, the transactions, and the configuration from the database.
/// </summary>
public class DatabaseTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public DatabaseTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Start_EmptyDatabase_CreatesSchemaAndSeedData()
  {
    await this.Factory.WithDbAsync(async db => {
      List<string> permissions = await db.Set<Core.Data.Entities.Permission>().Select(p => p.Code).ToListAsync(TestContext.Current.CancellationToken);
      List<string> administratorPermissions = await db.Set<Core.Data.Entities.RolePermission>()
        .Where(rp => rp.RoleId == Core.Shared.Roles.AdministratorId)
        .Select(rp => rp.Permission!.Code)
        .ToListAsync(TestContext.Current.CancellationToken);

      Assert.Superset(new HashSet<string> { "Files.View", "Files.Manage", "Access.View", "Access.Manage", "Configuration.View", "Configuration.Manage", "Content.View", "Content.Manage", "DataModel.View", "DataModel.Manage" }, permissions.ToHashSet());
      Assert.Equivalent(new[] { "Files.Manage", "Access.Manage", "Configuration.Manage", "Content.Manage", "DataModel.Manage" }, administratorPermissions);
      Assert.True(await db.Set<Content.Data.Entities.FieldType>().AnyAsync(TestContext.Current.CancellationToken));
      Assert.Equal(2, await db.Set<Core.Data.Entities.CredentialType>().CountAsync(TestContext.Current.CancellationToken));
      Assert.True(await db.Set<Core.Data.Entities.Culture>().AnyAsync(c => c.Id == "en", TestContext.Current.CancellationToken));
    });
  }

  [Fact]
  public async Task Create_DuplicateWithAnotherCase_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("Planet");

    await admin.PostJsonAsync("/api/v1/roles", new { code, name = code });

    HttpResponseMessage roleResponse = await admin.PostAsync("/api/v1/roles", new { code = code.ToUpperInvariant(), name = code });
    HttpResponseMessage classResponse1 = await admin.PostAsync("/api/v1/classes", new { code, slug = code.ToLowerInvariant(), name = "Planet", pluralName = "Planets" });
    HttpResponseMessage classResponse2 = await admin.PostAsync("/api/v1/classes", new { code = code.ToUpperInvariant(), slug = code.ToLowerInvariant() + "-x", name = "Planet", pluralName = "Planets" });

    Assert.Equal(HttpStatusCode.BadRequest, roleResponse.StatusCode);
    Assert.Equal(HttpStatusCode.Created, classResponse1.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, classResponse2.StatusCode);
  }

  [Fact]
  public async Task DeleteClass_RemovesItsMembersObjectsPropertiesAndPermissions()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    TestClass @class = await content.CreateClassAsync("Cascade");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText", isLocalizable: true);
    await content.EnableApiMethodAsync(@class, "GET");

    int objectId = await content.CreateObjectIdAsync(@class, new { title = "Launch pad 39A" });
    HttpResponseMessage response = await (await this.AdminAsync()).DeleteAsync($"/api/v1/classes/{@class.Id}");

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    await this.Factory.WithDbAsync(async db => {
      Assert.False(await db.Set<Content.Data.Entities.Member>().AnyAsync(m => m.ClassId == @class.Id, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Content.Data.Entities.Object>().AnyAsync(o => o.Id == objectId, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Content.Data.Entities.Property>().AnyAsync(p => p.ObjectId == objectId, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Content.Data.Entities.LocalizedProperty>().AnyAsync(lp => lp.Property!.ObjectId == objectId, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Content.Data.Entities.ClassApiMethod>().AnyAsync(am => am.ClassId == @class.Id, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Core.Data.Entities.Permission>().AnyAsync(p => p.Code.StartsWith($"Content.{@class.Code}."), TestContext.Current.CancellationToken));
    });
  }

  // The relation members of other classes stay without the related class (and their values), until it's set again.
  [Fact]
  public async Task DeleteClass_KeepsRelationMembersOfOtherClasses()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass category = await content.CreateClassAsync("Category");
    TestClass post = await content.CreateClassAsync("Post");

    await content.AddMemberAsync(category, "title", "singleLinePlainText");
    await content.AddMemberAsync(post, "title", "singleLinePlainText");

    int memberId = await content.AddMemberAsync(post, "category", "relation", new { Class = category.Id });
    int categoryId = await content.CreateObjectIdAsync(category, new { title = "Missions" });
    int postId = await content.CreateObjectIdAsync(post, new { title = "Mars landing", category = categoryId });

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/classes/{category.Id}")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/members/{memberId}")).StatusCode);

    JsonNode @object = await admin.GetJsonAsync($"{post.Url}/{postId}?include=category");

    Assert.Equal("Mars landing", @object["title"]!.GetValue<string>());
    Assert.Null(@object["category"]);
  }

  [Fact]
  public async Task DeleteUser_RemovesCredentialsRefreshTokensAndRoles()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage response = await (await this.AdminAsync()).DeleteAsync($"/api/v1/users/{user.Id}");

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    await this.Factory.WithDbAsync(async db => {
      Assert.False(await db.Set<Core.Data.Entities.Credential>().AnyAsync(c => c.UserId == user.Id, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Core.Data.Entities.RefreshToken>().AnyAsync(rt => rt.UserId == user.Id, TestContext.Current.CancellationToken));
      Assert.False(await db.Set<Core.Data.Entities.UserRole>().AnyAsync(ur => ur.UserId == user.Id, TestContext.Current.CancellationToken));
    });
  }

  [Fact]
  public async Task DeleteCulture_RemovesItsLocalizations()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);

    await content.EnsureCultureAsync("de", "German");

    TestClass @class = await content.CreateClassAsync("Culture");

    await content.AddMemberAsync(@class, "title", "singleLinePlainText", isLocalizable: true);

    int objectId = await content.CreateObjectIdAsync(@class, new { title = new { en = "Moon", de = "Mond" } });
    HttpResponseMessage response = await admin.DeleteAsync("/api/v1/cultures/de");
    JsonNode @object = await admin.GetJsonAsync($"{@class.Url}/{objectId}?culture=*");

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal("Moon", @object["title"]!["en"]!.GetValue<string>());
    Assert.Null(@object["title"]!["de"]);
  }

  [Fact]
  public async Task InTransaction_Exception_RollsBackAndSkipsAfterCommitActions()
  {
    string code = Unique("Rollback");
    bool isAfterCommitActionRun = false;

    await Assert.ThrowsAsync<InvalidOperationException>(() => this.Factory.WithDbAsync(db => db.InTransactionAsync(async () => {
      db.Add(new Core.Data.Entities.Role { Name = code, Code = code });
      await db.SaveChangesAsync(TestContext.Current.CancellationToken);
      await db.AfterCommitAsync(() => {
        isAfterCommitActionRun = true;
        return Task.CompletedTask;
      });

      throw new InvalidOperationException("The operation fails after the first save.");
    }, TestContext.Current.CancellationToken)));

    Assert.False(isAfterCommitActionRun);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.Role>().AnyAsync(r => r.Code == code, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task InTransaction_NestedAndOutside_WorkAsExpected()
  {
    string outerCode = Unique("Outer");
    string innerCode = Unique("Inner");
    List<string> actions = [];

    await this.Factory.WithDbAsync(async db => {
      // Outside a transaction the action runs at once.
      await db.AfterCommitAsync(() => {
        actions.Add("outside");
        return Task.CompletedTask;
      });

      await db.InTransactionAsync(async () => {
        db.Add(new Core.Data.Entities.Role { Name = outerCode, Code = outerCode });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        await db.InTransactionAsync(async () => {
          db.Add(new Core.Data.Entities.Role { Name = innerCode, Code = innerCode });
          await db.SaveChangesAsync(TestContext.Current.CancellationToken);
          await db.AfterCommitAsync(() => {
            actions.Add("inner");
            return Task.CompletedTask;
          });
        }, TestContext.Current.CancellationToken);

        // The nested transaction is a part of the outer one, so its actions wait for the outer commit.
        Assert.DoesNotContain("inner", actions);
      }, TestContext.Current.CancellationToken);
    });

    Assert.Equal(["outside", "inner"], actions);
    Assert.Equal(2, await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.Role>().CountAsync(r => r.Code == outerCode || r.Code == innerCode, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task ChangedConfiguration_SmtpIsNotSetUp_IsSaved()
  {
    // The SMTP options are watched (as by the SMTP email sender), so they are created again on each reload.
    _ = this.Factory.Services.GetRequiredService<IOptionsMonitor<SmtpOptions>>().CurrentValue;

    ApiClient admin = await this.AdminAsync();
    string code = Unique("Site");
    int configurationId = (await admin.PostJsonAsync("/api/v1/configurations", new { code, name = code }))["id"]!.GetValue<int>();

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/configurations/{configurationId}")).StatusCode);
  }

  [Fact]
  public async Task ChangedVariable_IsInConfigurationAfterReload()
  {
    ApiClient admin = await this.AdminAsync();
    string code = Unique("Site");
    int configurationId = (await admin.PostJsonAsync("/api/v1/configurations", new { code, name = code }))["id"]!.GetValue<int>();

    await admin.PostJsonAsync("/api/v1/variables", new { configuration = new { id = configurationId }, code = "Title", name = "Title", value = "To the Moon and back" });

    IConfigurationRoot configuration = (IConfigurationRoot)this.Factory.Services.GetRequiredService<IConfiguration>();

    configuration.Reload();
    Assert.Equal("To the Moon and back", configuration[$"{code.ToUpperInvariant()}:TITLE"]);
  }

  [Fact]
  public async Task ProtectedSection_IsRejectedByApiAndIgnoredInDatabase()
  {
    IConfigurationRoot configuration = (IConfigurationRoot)this.Factory.Services.GetRequiredService<IConfiguration>();
    string? serverKey = configuration["AccessTokenGenerator:ServerKey"];
    HttpResponseMessage response = await (await this.AdminAsync()).PostAsync("/api/v1/configurations", new { code = "AccessTokenGenerator", name = "Tokens" });

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    // E.g. it's created by a previous version.
    await this.Factory.WithDbAsync(async db => {
      db.Add(new Core.Data.Entities.Configuration {
        Code = "accesstokengenerator",
        Name = "Tokens",
        Variables = [new Core.Data.Entities.Variable { Code = "ServerKey", Name = "Key", Value = "All your base are belong to us, all your base are belong to us" }]
      });
      return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    });
    configuration.Reload();
    Assert.NotNull(serverKey);
    Assert.Equal(serverKey, configuration["AccessTokenGenerator:ServerKey"]);
  }
}
