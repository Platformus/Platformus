// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.Signing;

namespace Platformus.UnitTests.Authentication;

/// <summary>
/// The access tokens.
/// </summary>
public class AccessTokenGeneratorTests
{
  private readonly AccessTokenGenerator accessTokenGenerator = CreateAccessTokenGenerator();

  [Fact]
  public void Generate_HasUserRolesAndDistinctPermissions()
  {
    Permission contentManage = new Permission { Code = "Content.Manage" };
    User user = new User {
      Id = 42,
      Name = "Captain Nova",
      UserRoles = [
        new UserRole { Role = new Role { Code = "Editors", RolePermissions = [new RolePermission { Permission = contentManage }] } },
        new UserRole { Role = new Role { Code = "Authors", RolePermissions = [new RolePermission { Permission = contentManage }, new RolePermission { Permission = new Permission { Code = "Files.View" } }] } }
      ]
    };

    JsonWebToken token = new JsonWebToken(this.accessTokenGenerator.Generate(user));

    Assert.Equal("42", token.Subject);
    Assert.Equal("Issuer", token.Issuer);
    Assert.Equal(["Audience"], token.Audiences);
    Assert.Equal(["Editors", "Authors"], token.Claims.Where(c => c.Type == "Role").Select(c => c.Value));
    Assert.Equal(["Content.Manage", "Files.View"], token.Claims.Where(c => c.Type == "Permission").Select(c => c.Value));
  }

  [Fact]
  public void Generate_ExpiresAfterConfiguredMinutes()
  {
    DateTime before = DateTime.UtcNow;
    JsonWebToken token = new JsonWebToken(this.accessTokenGenerator.Generate(new User { Id = 1, Name = "Space tourist", UserRoles = [] }));

    Assert.InRange(token.ValidTo, before.AddMinutes(15).AddSeconds(-2), DateTime.UtcNow.AddMinutes(15).AddSeconds(2));
  }

  private static AccessTokenGenerator CreateAccessTokenGenerator()
  {
    IOptions<AccessTokenGeneratorOptions> options = Options.Create(new AccessTokenGeneratorOptions {
      ServerKey = "unit-test-server-key-0123456789-abcdefghijklmnop",
      Issuer = "Issuer",
      Audience = "Audience",
      Expires = 15
    });

    return new AccessTokenGenerator(options, new Signer(options, TimeProvider.System), TimeProvider.System);
  }
}
