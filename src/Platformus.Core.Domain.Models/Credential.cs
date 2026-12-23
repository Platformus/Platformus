// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// Credential a user logs in with (e.g. email and password).
/// </summary>
public class Credential : IModel<Data.Entities.Credential, CredentialFilter>
{
  /// <summary>
  /// Credential ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// User the credential belongs to.
  /// </summary>
  public User? User { get; set; }

  /// <summary>
  /// Credential type.
  /// </summary>
  public CredentialType? CredentialType { get; set; }

  /// <summary>
  /// Identifier (e.g. email), unique within the credential type.
  /// </summary>
  public string? Identifier { get; set; }

  /// <summary>
  /// Secret (e.g. password hash).
  /// </summary>
  public string? Secret { get; set; }

  /// <summary>
  /// Extra data, if the login method needs it.
  /// </summary>
  public string? Extra { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public Credential() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public Credential(Data.Entities.Credential credentialEntity) : this(credentialEntity, mapUser: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public Credential(Data.Entities.Credential credentialEntity, bool mapUser = true, bool mapCredentialType = true)
  {
    this.Id = credentialEntity.Id;
    this.User = mapUser ? credentialEntity.User == null ? new User { Id = credentialEntity.UserId } : new User(credentialEntity.User, mapCredentials: false) : null;
    this.CredentialType = mapCredentialType ? credentialEntity.CredentialType == null ? new CredentialType { Id = credentialEntity.CredentialTypeId } : new CredentialType(credentialEntity.CredentialType, mapCredentials: false) : null;
    this.Identifier = credentialEntity.Identifier;
    this.Secret = credentialEntity.Secret;
    this.Extra = credentialEntity.Extra;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.Credential ToEntity()
  {
    return new Data.Entities.Credential {
      Id = this.Id,
      UserId = this.User?.Id ?? 0,
      CredentialTypeId = this.CredentialType!.Id,
      Identifier = this.CredentialType!.Id == CredentialTypes.EmailAndPassword ? EmailNormalizer.Normalize(this.Identifier!) : this.Identifier!,
      Secret = this.Secret,
      Extra = this.Extra
    };
  }
}
