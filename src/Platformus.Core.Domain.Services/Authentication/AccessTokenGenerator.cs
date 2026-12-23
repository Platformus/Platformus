// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Signing;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Creates access tokens (JWT) signed with HMAC-SHA256 with a key derived from the server key (see
/// <see cref="CreateSecurityKey"/>), using <see cref="AccessTokenGeneratorOptions"/>.
/// </summary>
public class AccessTokenGenerator : IAccessTokenGenerator
{
  private const string SigningPurpose = "AccessTokens";

  private readonly AccessTokenGeneratorOptions accessTokenGeneratorOptions;
  private readonly Signer signer;
  private readonly TimeProvider timeProvider;

  /// <summary>
  /// Creates the generator.
  /// </summary>
  public AccessTokenGenerator(IOptions<AccessTokenGeneratorOptions> accessTokenGeneratorOptions, Signer signer, TimeProvider timeProvider)
  {
    this.accessTokenGeneratorOptions = accessTokenGeneratorOptions.Value;
    this.signer = signer;
    this.timeProvider = timeProvider;
  }

  /// <inheritdoc/>
  public string Generate(User user)
  {
    SecurityTokenDescriptor securityTokenDescriptor = new SecurityTokenDescriptor {
      Issuer = this.accessTokenGeneratorOptions.Issuer,
      Audience = this.accessTokenGeneratorOptions.Audience,
      Subject = new ClaimsIdentity(UserClaims.Create(user)),
      Expires = this.timeProvider.GetUtcNow().UtcDateTime.AddMinutes(this.accessTokenGeneratorOptions.Expires),
      SigningCredentials = new SigningCredentials(CreateSecurityKey(this.signer), SecurityAlgorithms.HmacSha256)
    };

    return new JsonWebTokenHandler().CreateToken(securityTokenDescriptor);
  }

  /// <summary>
  /// Creates the key that signs and validates the access tokens.
  /// </summary>
  /// <param name="signer">Signer that derives the key from the server key.</param>
  /// <returns>Security key.</returns>
  public static SecurityKey CreateSecurityKey(Signer signer)
  {
    return new SymmetricSecurityKey(signer.DeriveKey(SigningPurpose));
  }
}
