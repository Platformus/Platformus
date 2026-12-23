// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="LocalizedField"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class LocalizedFieldValidator : AbstractValidator<LocalizedField>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="validateField">
  /// Whether to validate the field reference. It's off when the DTO is validated as a part of the field.
  /// </param>
  public LocalizedFieldValidator(bool validateField = true)
  {
    if (validateField)
      this.RuleFor(lf => lf.Field).NotNull().DependentRules(() => {
        this.RuleFor(lf => lf.Field!.Id).GreaterThan(0);
      });

    this.RuleFor(lf => lf.Culture).NotNull().DependentRules(() => {
      this.RuleFor(lf => lf.Culture!.Id).NotEmpty().Length(2, 2);
    });

    this.RuleFor(lf => lf.Name).NotEmpty().MaximumLength(64);
  }
}
