// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Profile of the logged-in user. Only the name can be changed.
/// </summary>
public class Profile
{
  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Email the user logs in with. Read-only.
  /// </summary>
  public string? Email { get; set; }

  /// <summary>
  /// Registration time (UTC). Read-only.
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// Codes of the roles of the user. Read-only.
  /// </summary>
  public IEnumerable<string>? Roles { get; set; }

  /// <summary>
  /// Codes of the permissions of the user (e.g. the admin panel shows only what the user can use). Read-only.
  /// </summary>
  public IEnumerable<string>? Permissions { get; set; }
}
