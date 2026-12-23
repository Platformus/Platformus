// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="MenuItem"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class MenuItemValidator : AbstractValidator<MenuItem>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="validateMenu">
  /// Whether to validate the menu reference. It's off when the DTO is validated as a part of the menu.
  /// </param>
  public MenuItemValidator(bool validateMenu = true)
  {
    if (validateMenu)
      this.RuleFor(mi => mi.Menu).NotNull().DependentRules(() => {
        this.RuleFor(mi => mi.Menu!.Id).GreaterThan(0);
      });

    this.RuleFor(mi => mi.Url).MaximumLength(128);
    this.RuleFor(mi => mi.Position).GreaterThanOrEqualTo(0);

    this.When(mi => mi.LocalizedMenuItems != null, () => {
      this.RuleForEach(mi => mi.LocalizedMenuItems!).SetValidator(new LocalizedMenuItemValidator(validateMenuItem: false));
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(mi => mi.Id).NotEmpty();
    });
  }
}
