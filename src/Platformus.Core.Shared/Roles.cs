// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Seeded roles.
/// </summary>
public class Roles
{
  /// <summary>
  /// ID of the seeded administrator role. The modules grant their permissions to it in their seed data.
  /// </summary>
  public const int AdministratorId = 1;

  /// <summary>
  /// Code of the administrator role, which has all the permissions.
  /// </summary>
  public const string AdministratorCode = "Administrator";
}
