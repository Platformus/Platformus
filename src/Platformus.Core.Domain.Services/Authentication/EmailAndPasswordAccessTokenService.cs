// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Issues access tokens by email and password.
/// </summary>
public class EmailAndPasswordAccessTokenService : AccessTokenServiceBase
{
  private readonly IService<int, Credential, CredentialFilter> credentialService;
  private readonly IPasswordHasher passwordHasher;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public EmailAndPasswordAccessTokenService(
    IService<int, Credential, CredentialFilter> credentialService,
    IRefreshTokenService refreshTokenService,
    IAccessTokenGenerator accessTokenGenerator,
    IPasswordHasher passwordHasher
    ) : base(refreshTokenService, accessTokenGenerator)
  {
    this.credentialService = credentialService;
    this.passwordHasher = passwordHasher;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Uses <see cref="AccessTokenRequest.Identifier"/> as the email and <see cref="AccessTokenRequest.Secret"/> as the password.
  /// </remarks>
  public override async Task<AccessTokenResponse?> CreateAsync(AccessTokenRequest request, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrEmpty(request.Identifier) || string.IsNullOrEmpty(request.Secret)) return null;

    IEnumerable<Credential>? credentials = await this.credentialService.GetAllAsync(
      new CredentialFilter(
        credentialType: new CredentialTypeFilter(id: new StringFilter(equals: CredentialTypes.EmailAndPassword)),
        identifier: new StringFilter(equals: EmailNormalizer.Normalize(request.Identifier))
      ),
      inclusions: [UserClaims.CredentialInclusion],
      cancellationToken: cancellationToken
    );

    Credential? credential = credentials?.FirstOrDefault();

    if (credential == null)
    {
      // The password is hashed anyway, so the response time doesn't reveal whether the email is registered.
      this.passwordHasher.Hash(request.Secret);
      return null;
    }

    if (!this.passwordHasher.Verify(request.Secret, credential.Secret ?? string.Empty))
      return null;

    return await this.CreateAccessTokenAsync(credential.User!, cancellationToken);
  }
}
