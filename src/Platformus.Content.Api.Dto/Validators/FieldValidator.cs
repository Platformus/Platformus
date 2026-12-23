// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Core.Api.Dto.Validators;
using Entities = Platformus.Content.Data.Entities;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Field"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class FieldValidator : AbstractValidator<Field>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  /// <param name="validateForm">
  /// Whether to validate the form reference. It's off when the DTO is validated as a part of the form.
  /// </param>
  public FieldValidator(IUniquenessChecker? uniquenessChecker = null, bool validateForm = true)
  {
    if (validateForm)
      this.RuleFor(f => f.Form).NotNull().DependentRules(() => {
        this.RuleFor(f => f.Form!.Id).GreaterThan(0);
      });

    this.RuleFor(f => f.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);

    // The code is unique within the form. A field saved with its form is checked by the form validator instead.
    if (uniquenessChecker != null && validateForm)
      this.RuleFor(f => f.Code)
        .MustAsync((field, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Field>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != field.Id && e.FormId == field.Form!.Id, cancellationToken))
        .When(f => f.Form != null)
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(f => f.FieldType).NotNull().DependentRules(() => {
      this.RuleFor(f => f.FieldType!.Id).NotEmpty();
    });

    this.RuleFor(f => f.FileExtensions).MaximumLength(256);
    this.RuleFor(f => f.Position).GreaterThanOrEqualTo(0);

    this.When(f => f.LocalizedFields != null, () => {
      this.RuleForEach(f => f.LocalizedFields!).SetValidator(new LocalizedFieldValidator(validateField: false));
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(f => f.Id).NotEmpty();
    });
  }
}
