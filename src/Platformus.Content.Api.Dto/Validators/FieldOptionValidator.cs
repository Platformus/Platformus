// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="FieldOption"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class FieldOptionValidator : AbstractValidator<FieldOption>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="validateField">
  /// Whether to validate the field reference. It's off when the DTO is validated as a part of the field.
  /// </param>
  public FieldOptionValidator(bool validateField = true)
  {
    if (validateField)
      this.RuleFor(fo => fo.Field).NotNull().DependentRules(() => {
        this.RuleFor(fo => fo.Field!.Id).GreaterThan(0);
      });

    this.RuleFor(fo => fo.Position).GreaterThanOrEqualTo(0);

    this.When(fo => fo.LocalizedFieldOptions != null, () => {
      this.RuleForEach(fo => fo.LocalizedFieldOptions!).SetValidator(new LocalizedFieldOptionValidator(validateFieldOption: false));
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(fo => fo.Id).NotEmpty();
    });
  }
}
