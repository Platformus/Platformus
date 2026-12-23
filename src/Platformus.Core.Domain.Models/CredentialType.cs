// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Login method (e.g. email and password).
/// </summary>
public class CredentialType : IModel<Data.Entities.CredentialType, CredentialTypeFilter>
{
  /// <summary>
  /// Credential type ID (e.g. "emailAndPassword").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Localization key of the name (e.g. "CredentialTypes.EmailAndPassword").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Sort order.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Credentials of this type.
  /// </summary>
  public IEnumerable<Credential>? Credentials { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public CredentialType() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public CredentialType(Data.Entities.CredentialType credentialTypeEntity) : this(credentialTypeEntity, mapCredentials: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public CredentialType(Data.Entities.CredentialType credentialTypeEntity, bool mapCredentials = true)
  {
    this.Id = credentialTypeEntity.Id;
    this.Name = credentialTypeEntity.Name;
    this.Position = credentialTypeEntity.Position;
    this.Credentials = mapCredentials ? credentialTypeEntity.Credentials?.Select(c => new Credential(c, mapCredentialType: false)).ToList() : null;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects aren't included.
  /// </remarks>
  public Data.Entities.CredentialType ToEntity()
  {
    return new Data.Entities.CredentialType {
      Id = this.Id,
      Name = this.Name!,
      Position = this.Position ?? 0
    };
  }
}
