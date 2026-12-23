// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Login"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class LoginValidator : AbstractValidator<Login>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public LoginValidator()
  {
    this.RuleFor(l => l.Email).NotEmpty().MaximumLength(64);
    this.RuleFor(l => l.Password).NotEmpty().MaximumLength(64);
  }
}
