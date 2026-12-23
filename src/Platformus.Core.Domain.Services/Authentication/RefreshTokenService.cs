// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using System.Text;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Issues, rotates, and revokes refresh tokens.
/// Only token hashes are stored, so the tokens can't be taken from the database.
/// Each token can be used once (using it issues a new one).
/// If a used token is used again after the reuse interval, it's considered stolen, and all the user's refresh tokens
/// are revoked (both the attacker and the user have to log in again).
/// </summary>
public class RefreshTokenService : IRefreshTokenService
{
  private readonly DbContext dbContext;
  private readonly IService<int, User, UserFilter> userService;
  private readonly IRefreshTokenGenerator refreshTokenGenerator;
  private readonly RefreshTokenOptions options;
  private readonly ILogger<RefreshTokenService> logger;
  private readonly TimeProvider timeProvider;

  private IQueryable<Data.Entities.RefreshToken> RefreshTokens => this.dbContext.Set<Data.Entities.RefreshToken>();

  /// <summary>
  /// Creates the service.
  /// </summary>
  public RefreshTokenService(DbContext dbContext, IService<int, User, UserFilter> userService, IRefreshTokenGenerator refreshTokenGenerator, IOptions<RefreshTokenOptions> options, ILogger<RefreshTokenService> logger, TimeProvider timeProvider)
  {
    this.dbContext = dbContext;
    this.userService = userService;
    this.refreshTokenGenerator = refreshTokenGenerator;
    this.options = options.Value;
    this.logger = logger;
    this.timeProvider = timeProvider;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Also deletes the user's expired tokens.
  /// </remarks>
  public async Task<string> CreateAsync(int userId, CancellationToken cancellationToken = default)
  {
    string refreshToken = this.refreshTokenGenerator.Generate();
    DateTime now = this.timeProvider.GetUtcNow().UtcDateTime;

    // Expired tokens aren't needed anymore, even to detect their reuse.
    await this.RefreshTokens.Where(rt => rt.UserId == userId && rt.Created < now.AddMinutes(-this.options.Expires)).ExecuteDeleteAsync(cancellationToken);
    this.dbContext.Add(new Data.Entities.RefreshToken { Id = Hash(refreshToken), UserId = userId, Created = now });
    await this.dbContext.SaveChangesAsync(cancellationToken);
    return refreshToken;
  }

  /// <inheritdoc/>
  public async Task<User?> UseAsync(string refreshToken, CancellationToken cancellationToken = default)
  {
    string id = Hash(refreshToken);
    DateTime now = this.timeProvider.GetUtcNow().UtcDateTime;
    var refreshTokenEntity = await this.RefreshTokens.Where(rt => rt.Id == id).Select(rt => new { rt.UserId, rt.Created }).FirstOrDefaultAsync(cancellationToken);

    if (refreshTokenEntity == null || refreshTokenEntity.Created < now.AddMinutes(-this.options.Expires))
      return null;

    // The token is marked as used only if it isn't yet, so concurrent requests can't both use it as a new one.
    int count = await this.RefreshTokens.Where(rt => rt.Id == id && rt.Used == null).ExecuteUpdateAsync(s => s.SetProperty(rt => rt.Used, now), cancellationToken);

    if (count == 0)
    {
      DateTime? used = await this.RefreshTokens.Where(rt => rt.Id == id).Select(rt => rt.Used).FirstOrDefaultAsync(cancellationToken);

      // The token was revoked meanwhile (e.g. the user logged out).
      if (used == null)
        return null;

      // Too late to be a concurrent request (e.g. from another browser tab), so the token is considered stolen.
      if (used < now.AddSeconds(-this.options.ReuseInterval))
      {
        // The tokens are revoked even if the request is aborted meanwhile.
        await this.RefreshTokens.Where(rt => rt.UserId == refreshTokenEntity.UserId).ExecuteDeleteAsync(CancellationToken.None);
        this.logger.LogWarning("The used refresh token of the user {UserId} is used again, so all the refresh tokens of the user are revoked.", refreshTokenEntity.UserId);
        return null;
      }
    }

    return await this.userService.GetByIdAsync(
      refreshTokenEntity.UserId,
      [UserClaims.UserInclusion],
      cancellationToken
    );
  }

  /// <inheritdoc/>
  public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
  {
    string id = Hash(refreshToken);

    await this.RefreshTokens.Where(rt => rt.Id == id).ExecuteDeleteAsync(cancellationToken);
  }

  /// <inheritdoc/>
  public async Task RevokeAllAsync(int userId, CancellationToken cancellationToken = default)
  {
    await this.RefreshTokens.Where(rt => rt.UserId == userId).ExecuteDeleteAsync(cancellationToken);
  }

  // SHA-256 hash of a token. The tokens are random enough to need no salt.
  private static string Hash(string refreshToken)
  {
    return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
  }
}
