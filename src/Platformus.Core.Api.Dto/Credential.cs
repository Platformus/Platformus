// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Credential a user logs in with (e.g. email and password) or an app authenticates with (an API key).
/// </summary>
[Magicalized("/api/v1/credentials", HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete)]
[AuthorizedOnly($"{nameof(Credential)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Credential)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Credential)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Credential)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Credential : IDto<Domain.Models.Credential>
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
  /// Identifier (e.g. email), unique within the credential type. The identifier of an API key is generated.
  /// </summary>
  public string? Identifier { get; set; }

  /// <summary>
  /// Secret (e.g. password). It is hashed before saving and never returned, except for the whole key of a created
  /// API key (it's generated, and it's the only time it can be shown).
  /// </summary>
  public string? Secret { get; set; }

  /// <summary>
  /// Extra data, if the login method needs it. It is never returned.
  /// </summary>
  public string? Extra { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Credential() { }

  /// <summary>
  /// Creates a DTO from the model, leaving out the secret and extra data.
  /// </summary>
  public Credential(Domain.Models.Credential credentialModel)
  {
    this.Id = credentialModel.Id;
    this.User = credentialModel.User == null ? null : new User(credentialModel.User);
    this.CredentialType = credentialModel.CredentialType == null ? null : new CredentialType(credentialModel.CredentialType);
    this.Identifier = credentialModel.Identifier;
  }

  /// <inheritdoc/>
  public Domain.Models.Credential ToModel()
  {
    return new Domain.Models.Credential {
      Id = this.Id,
      User = this.User?.ToModel(),
      CredentialType = this.CredentialType?.ToModel(),
      Identifier = this.Identifier,
      Secret = this.Secret,
      Extra = this.Extra
    };
  }
}
