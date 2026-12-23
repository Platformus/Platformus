// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="User"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class UserValidator : AbstractValidator<User>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public UserValidator()
  {
    this.RuleFor(u => u.Name).NotEmpty().MaximumLength(64);

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(u => u.Id).NotEmpty();
    });
  }
}
