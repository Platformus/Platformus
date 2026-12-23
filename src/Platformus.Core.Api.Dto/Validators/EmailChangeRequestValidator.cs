// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="EmailChangeRequest"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class EmailChangeRequestValidator : AbstractValidator<EmailChangeRequest>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public EmailChangeRequestValidator()
  {
    this.RuleFor(ecr => ecr.Email).NotEmpty().MaximumLength(64).EmailAddress();
    this.RuleFor(ecr => ecr.Password).NotEmpty().MaximumLength(Passwords.MaximumLength);
  }
}
