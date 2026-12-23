// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="RolePermission"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class RolePermissionValidator : AbstractValidator<RolePermission>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public RolePermissionValidator()
  {
    this.RuleFor(rp => rp.Role).NotNull().DependentRules(() => {
      this.RuleFor(rp => rp.Role!.Id).GreaterThan(0);
    });

    this.RuleFor(rp => rp.Permission).NotNull().DependentRules(() => {
      this.RuleFor(rp => rp.Permission!.Id).GreaterThan(0);
    });
  }
}
