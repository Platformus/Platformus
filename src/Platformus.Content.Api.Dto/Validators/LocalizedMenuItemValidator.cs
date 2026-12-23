// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="LocalizedMenuItem"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class LocalizedMenuItemValidator : AbstractValidator<LocalizedMenuItem>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="validateMenuItem">
  /// Whether to validate the menu item reference. It's off when the DTO is validated as a part of the menu item.
  /// </param>
  public LocalizedMenuItemValidator(bool validateMenuItem = true)
  {
    if (validateMenuItem)
      this.RuleFor(lmi => lmi.MenuItem).NotNull().DependentRules(() => {
        this.RuleFor(lmi => lmi.MenuItem!.Id).GreaterThan(0);
      });

    this.RuleFor(lmi => lmi.Culture).NotNull().DependentRules(() => {
      this.RuleFor(lmi => lmi.Culture!.Id).NotEmpty().Length(2, 2);
    });

    this.RuleFor(lmi => lmi.Name).NotEmpty().MaximumLength(64);
  }
}
