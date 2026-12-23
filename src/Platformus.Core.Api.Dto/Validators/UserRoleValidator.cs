// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="UserRole"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class UserRoleValidator : AbstractValidator<UserRole>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public UserRoleValidator()
  {
    this.RuleFor(ur => ur.User).NotNull().DependentRules(() => {
      this.RuleFor(ur => ur.User!.Id).GreaterThan(0);
    });

    this.RuleFor(ur => ur.Role).NotNull().DependentRules(() => {
      this.RuleFor(ur => ur.Role!.Id).GreaterThan(0);
    });
  }
}
