// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// Login method (e.g. email and password).
/// </summary>
public class CredentialType : IEntity<string>
{
  /// <summary>
  /// Credential type ID (e.g. "emailAndPassword").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Localization key of the name (e.g. "CredentialTypes.EmailAndPassword").
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Sort order.
  /// </summary>
  public int Position { get; set; }

  /// <summary>
  /// Credentials of this type.
  /// </summary>
  public virtual ICollection<Credential>? Credentials { get; set; }
}
