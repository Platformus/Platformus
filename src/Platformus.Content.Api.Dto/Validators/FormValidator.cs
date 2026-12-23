// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Core.Api.Dto.Validators;
using Entities = Platformus.Content.Data.Entities;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Form"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class FormValidator : AbstractValidator<Form>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public FormValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(f => f.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(f => f.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);

    if (uniquenessChecker != null)
      this.RuleFor(f => f.Code)
        .MustAsync((form, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Form>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != form.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(f => f.RedirectUrl).MaximumLength(128);
    this.When(f => f.LocalizedForms != null, () => {
      this.RuleForEach(f => f.LocalizedForms!).SetValidator(new LocalizedFormValidator());
    });

    this.When(f => f.Fields != null, () => {
      this.RuleForEach(f => f.Fields!).SetValidator(new FieldValidator(validateForm: false));

      // The fields saved with the form are checked against each other (the existing ones are replaced by them).
      this.RuleFor(f => f.Fields!)
        .Must(fields => fields.Where(f => !string.IsNullOrEmpty(f.Code)).GroupBy(f => f.Code, StringComparer.OrdinalIgnoreCase).All(g => g.Count() == 1))
        .WithMessage("The codes of the fields must be unique.");
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(f => f.Id).NotEmpty();
    });
  }
}
