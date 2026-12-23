// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Login method (e.g. email and password).
/// </summary>
[Magicalized("/api/v1/credential-types", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(CredentialType)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
public class CredentialType : IDto<Domain.Models.CredentialType>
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
  /// Creates an empty DTO.
  /// </summary>
  public CredentialType() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public CredentialType(Domain.Models.CredentialType credentialTypeModel)
  {
    this.Id = credentialTypeModel.Id;
    this.Name = credentialTypeModel.Name;
    this.Position = credentialTypeModel.Position;
    this.Credentials = credentialTypeModel.Credentials?.Select(c => new Credential(c)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.CredentialType ToModel()
  {
    return new Domain.Models.CredentialType {
      Id = this.Id,
      Name = this.Name,
      Position = this.Position
    };
  }
}
