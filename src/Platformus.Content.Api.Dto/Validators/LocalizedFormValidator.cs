// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="LocalizedForm"/> DTOs, both in the API and in the admin panel forms. They are validated as
/// the parts of the forms.
/// </summary>
public class LocalizedFormValidator : AbstractValidator<LocalizedForm>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public LocalizedFormValidator()
  {
    this.RuleFor(lf => lf.Culture).NotNull().DependentRules(() => {
      this.RuleFor(lf => lf.Culture!.Id).NotEmpty().Length(2, 2);
    });

    this.RuleFor(lf => lf.SubmitButtonTitle).MaximumLength(64);
  }
}
