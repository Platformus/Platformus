// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Buffers.Text;
using System.Globalization;
using System.Text;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Signing;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Domain.Services.Authentication;

/// <summary>
/// Generates and validates the account tokens without storing them.
/// A token is "{credential ID}[.{new email}].{expiration time}.{signature}", where the signature (see
/// <see cref="Signer.CreateToken"/>) is of the expiration time, the token data, and the credential value the token
/// changes (the password hash or the email). So a token can't be forged, prolonged, or used for another purpose, and
/// it can be used only once: the change invalidates all the tokens issued before.
/// </summary>
public class AccountTokenService : IAccountTokenService
{
  private const string PasswordResetPurpose = "PasswordReset";
  private const string EmailChangePurpose = "EmailChange";

  private readonly IService<int, Credential, CredentialFilter> credentialService;
  private readonly Signer signer;
  private readonly AccountOptions options;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public AccountTokenService(IService<int, Credential, CredentialFilter> credentialService, Signer signer, IOptions<AccountOptions> options)
  {
    this.credentialService = credentialService;
    this.signer = signer;
    this.options = options.Value;
  }

  /// <inheritdoc/>
  public string GeneratePasswordResetToken(Credential credential)
  {
    return $"{credential.Id}.{this.signer.CreateToken(PasswordResetPurpose, $"{credential.Id}.{credential.Secret}", TimeSpan.FromMinutes(this.options.PasswordResetExpires))}";
  }

  /// <inheritdoc/>
  public async Task<Credential?> ValidatePasswordResetTokenAsync(string token, CancellationToken cancellationToken = default)
  {
    string[] parts = token.Split('.', 2);

    if (parts.Length != 2)
      return null;

    Credential? credential = await this.GetCredentialAsync(parts[0], cancellationToken);

    if (credential == null || !this.signer.IsTokenValid(PasswordResetPurpose, $"{credential.Id}.{credential.Secret}", parts[1]))
      return null;

    return credential;
  }

  /// <inheritdoc/>
  public string GenerateEmailChangeToken(Credential credential, string email)
  {
    string encodedEmail = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(email));

    return $"{credential.Id}.{encodedEmail}.{this.signer.CreateToken(EmailChangePurpose, $"{credential.Id}.{email}.{credential.Identifier}", TimeSpan.FromMinutes(this.options.EmailChangeExpires))}";
  }

  /// <inheritdoc/>
  public async Task<(Credential Credential, string Email)?> ValidateEmailChangeTokenAsync(string token, CancellationToken cancellationToken = default)
  {
    string[] parts = token.Split('.', 3);

    if (parts.Length != 3)
      return null;

    string email;

    try
    {
      email = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[1]));
    }

    catch (FormatException)
    {
      return null;
    }

    Credential? credential = await this.GetCredentialAsync(parts[0], cancellationToken);

    if (credential == null || !this.signer.IsTokenValid(EmailChangePurpose, $"{credential.Id}.{email}.{credential.Identifier}", parts[2]))
      return null;

    return (credential, email);
  }

  // Gets the email and password credential (with its user) by the ID.
  private async Task<Credential?> GetCredentialAsync(string credentialId, CancellationToken cancellationToken = default)
  {
    if (!int.TryParse(credentialId, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
      return null;

    Credential? credential = await this.credentialService.GetByIdAsync(id, [new InclusionBuilder<Credential>().Add(c => c.User).Build()], cancellationToken);

    return credential?.CredentialType?.Id == CredentialTypes.EmailAndPassword ? credential : null;
  }
}
