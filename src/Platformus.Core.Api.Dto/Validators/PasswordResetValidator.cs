// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="PasswordReset"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class PasswordResetValidator : AbstractValidator<PasswordReset>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public PasswordResetValidator()
  {
    this.RuleFor(pr => pr.Token).NotEmpty().MaximumLength(256);
    this.RuleFor(pr => pr.Password).NotEmpty().MinimumLength(Passwords.MinimumLength).MaximumLength(Passwords.MaximumLength);
    this.RuleFor(pr => pr.PasswordConfirmation).NotEmpty().Equal(pr => pr.Password).WithMessage(Passwords.MismatchMessage);
  }
}
