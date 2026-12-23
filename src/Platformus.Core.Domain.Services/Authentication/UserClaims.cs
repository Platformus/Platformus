// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Security.Claims;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Platformus.Core.Domain.Models;
using PlatformusClaimTypes = Platformus.Core.Shared.ClaimTypes;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Creates the claims of a user, the same for the access tokens and the API keys, so the policies check them the same way.
/// </summary>
public static class UserClaims
{
  /// <summary>
  /// Includes the roles of a user with their permissions, as the claims are created from them.
  /// </summary>
  public static IInclusion<User> UserInclusion => new InclusionBuilder<User>()
    .Add(u => u.UserRoles)
    .ThenAdd(ur => ur.Role)
    .ThenAdd(r => r.RolePermissions)
    .ThenAdd(rp => rp.Permission)
    .Build();

  /// <summary>
  /// Includes the user of a credential with the roles and their permissions, as the claims are created from them.
  /// </summary>
  public static IInclusion<Credential> CredentialInclusion => new InclusionBuilder<Credential>()
    .Add(c => c.User)
    .ThenAdd(u => u.UserRoles)
    .ThenAdd(ur => ur.Role)
    .ThenAdd(r => r.RolePermissions)
    .ThenAdd(rp => rp.Permission)
    .Build();

  /// <summary>
  /// Creates the claims of the user: the ID ("sub"), the name, the role codes, and the permission codes.
  /// </summary>
  /// <param name="user">User with the roles and their permissions included (see <see cref="UserInclusion"/>).</param>
  /// <returns>Claims.</returns>
  public static IEnumerable<Claim> Create(User user)
  {
    return [
      new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
      new Claim(ClaimTypes.Name, user.Name!),
      ..user.UserRoles!.Select(ur => new Claim(PlatformusClaimTypes.Role, ur.Role!.Code!)),
      ..user.UserRoles!.SelectMany(ur => ur.Role!.RolePermissions!).Select(rp => rp.Permission!.Code!).Distinct().Select(code => new Claim(PlatformusClaimTypes.Permission, code))
    ];
  }
}
