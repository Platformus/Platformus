// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="PasswordResetRequest"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class PasswordResetRequestValidator : AbstractValidator<PasswordResetRequest>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public PasswordResetRequestValidator()
  {
    this.RuleFor(prr => prr.Email).NotEmpty().MaximumLength(64).EmailAddress();
  }
}
