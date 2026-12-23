// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="LocalizedFieldOption"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class LocalizedFieldOptionValidator : AbstractValidator<LocalizedFieldOption>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="validateFieldOption">
  /// Whether to validate the field option reference. It's off when the DTO is validated as a part of the field option.
  /// </param>
  public LocalizedFieldOptionValidator(bool validateFieldOption = true)
  {
    if (validateFieldOption)
      this.RuleFor(lfo => lfo.FieldOption).NotNull().DependentRules(() => {
        this.RuleFor(lfo => lfo.FieldOption!.Id).GreaterThan(0);
      });

    this.RuleFor(lfo => lfo.Culture).NotNull().DependentRules(() => {
      this.RuleFor(lfo => lfo.Culture!.Id).NotEmpty().Length(2, 2);
    });

    this.RuleFor(lfo => lfo.Value).NotEmpty().MaximumLength(128);
  }
}
