// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Platformus.Core.Api.Extensions;

/// <summary>
/// Access to the logged-in user's data.
/// </summary>
public static class ClaimsPrincipalExtensions
{
  /// <summary>
  /// Gets the ID of the user authenticated by the access token.
  /// </summary>
  /// <param name="principal">Authenticated user.</param>
  /// <returns>User ID.</returns>
  public static int GetUserId(this ClaimsPrincipal principal)
  {
    return int.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!, CultureInfo.InvariantCulture);
  }
}
