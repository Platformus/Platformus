// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Creates access tokens (JWT) for users.
/// </summary>
public interface IAccessTokenGenerator
{
  /// <summary>
  /// Creates a signed access token with the user ID, name, roles, and permissions as claims.
  /// </summary>
  /// <param name="user">User with the roles and their permissions included.</param>
  /// <returns>Access token.</returns>
  string Generate(User user);
}
