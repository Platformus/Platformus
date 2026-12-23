// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Credential a user logs in with (e.g. email and password).
/// </summary>
public class Credential : IEntity<int>
{
  /// <summary>
  /// Credential ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// ID of the user the credential belongs to.
  /// </summary>
  public int UserId { get; set; }

  /// <summary>
  /// ID of the credential type (e.g. "emailAndPassword").
  /// </summary>
  public string CredentialTypeId { get; set; } = null!;

  /// <summary>
  /// Identifier (e.g. email), unique within the credential type.
  /// </summary>
  public string Identifier { get; set; } = null!;

  /// <summary>
  /// Secret (e.g. password hash).
  /// </summary>
  public string? Secret { get; set; }

  /// <summary>
  /// Extra data, if the login method needs it.
  /// </summary>
  public string? Extra { get; set; }

  /// <summary>
  /// User the credential belongs to.
  /// </summary>
  public virtual User? User { get; set; }

  /// <summary>
  /// Credential type.
  /// </summary>
  public virtual CredentialType? CredentialType { get; set; }
}
