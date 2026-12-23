// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Profile"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class ProfileValidator : AbstractValidator<Profile>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public ProfileValidator()
  {
    this.RuleFor(p => p.Name).NotEmpty().MaximumLength(64);
  }
}
