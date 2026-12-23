// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="FormHandler"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class FormHandlerValidator : AbstractValidator<FormHandler>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="formHandlerChecker">
  /// Checks that the handler exists and its parameters are valid. It's available on the server only, so the admin panel
  /// doesn't check them.
  /// </param>
  public FormHandlerValidator(IFormHandlerChecker? formHandlerChecker = null)
  {
    this.RuleFor(fh => fh.Form).NotNull().DependentRules(() => {
      this.RuleFor(fh => fh.Form!.Id).GreaterThan(0);
    });

    this.RuleFor(fh => fh.CSharpClassName).NotEmpty().MaximumLength(256);
    if (formHandlerChecker != null)
      this.RuleFor(fh => fh.CSharpClassName)
        .Must(n => formHandlerChecker.Exists(n!))
        .When(fh => !string.IsNullOrEmpty(fh.CSharpClassName))
        .WithMessage("There is no handler with this class name.")
        .DependentRules(() => {
          this.RuleFor(fh => fh.Parameters).Custom((parameters, context) => {
            foreach (string error in formHandlerChecker.GetParameterErrors(context.InstanceToValidate.CSharpClassName ?? string.Empty, parameters?.ToJsonString()))
              context.AddFailure(error);
          });
        });

    this.RuleFor(fh => fh.Position).GreaterThanOrEqualTo(0);
    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(fh => fh.Id).NotEmpty();
    });
  }
}
