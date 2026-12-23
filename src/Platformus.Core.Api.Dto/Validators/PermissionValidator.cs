// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Permission"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class PermissionValidator : AbstractValidator<Permission>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public PermissionValidator()
  {
    this.RuleFor(p => p.Name).NotEmpty().MaximumLength(128);
    this.RuleFor(p => p.Code).NotEmpty().MaximumLength(64).Matches(Patterns.PermissionCode);
    this.RuleFor(p => p.Position).GreaterThanOrEqualTo(0);

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(p => p.Id).NotEmpty();
    });
  }
}
