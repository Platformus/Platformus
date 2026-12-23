// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Claim types Platformus stores in the access tokens.
/// </summary>
public class ClaimTypes
{
  /// <summary>
  /// Claims with the user's role codes.
  /// </summary>
  public const string Role = "Role";

  /// <summary>
  /// Claims with the user's permission codes, the policies of the API and the admin panel check them.
  /// </summary>
  public const string Permission = "Permission";
}
