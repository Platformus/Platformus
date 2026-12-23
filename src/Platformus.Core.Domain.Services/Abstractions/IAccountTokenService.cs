// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Models;

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Generates and validates the tokens of the links sent to the users by email: to reset the password and to confirm a
/// new email.
/// </summary>
public interface IAccountTokenService
{
  /// <summary>
  /// Generates a token to reset the password of the credential.
  /// </summary>
  /// <param name="credential">Email and password credential.</param>
  /// <returns>Token. It expires after the configured period or once the password is changed.</returns>
  string GeneratePasswordResetToken(Credential credential);

  /// <summary>
  /// Validates the password reset token.
  /// </summary>
  /// <param name="token">Token to validate.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Credential (with its user) the token is generated for, or <c>null</c> if the token is invalid, expired, or already used.
  /// </returns>
  Task<Credential?> ValidatePasswordResetTokenAsync(string token, CancellationToken cancellationToken = default);

  /// <summary>
  /// Generates a token to change the email of the credential to the new one.
  /// </summary>
  /// <param name="credential">Email and password credential.</param>
  /// <param name="email">New email.</param>
  /// <returns>Token. It expires after the configured period or once the email is changed.</returns>
  string GenerateEmailChangeToken(Credential credential, string email);

  /// <summary>
  /// Validates the email change token.
  /// </summary>
  /// <param name="token">Token to validate.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Credential (with its user) and the new email the token is generated for, or <c>null</c> if the token is invalid,
  /// expired, or already used.
  /// </returns>
  Task<(Credential Credential, string Email)?> ValidateEmailChangeTokenAsync(string token, CancellationToken cancellationToken = default);
}
