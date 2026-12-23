// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="PasswordChange"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class PasswordChangeValidator : AbstractValidator<PasswordChange>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public PasswordChangeValidator()
  {
    this.RuleFor(pc => pc.CurrentPassword).NotEmpty().MaximumLength(Passwords.MaximumLength);
    this.RuleFor(pc => pc.NewPassword).NotEmpty().MinimumLength(Passwords.MinimumLength).MaximumLength(Passwords.MaximumLength);
    this.RuleFor(pc => pc.NewPasswordConfirmation).NotEmpty().Equal(pc => pc.NewPassword).WithMessage(Passwords.MismatchMessage);
  }
}
