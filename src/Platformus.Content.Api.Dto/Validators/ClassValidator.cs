// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Core.Api.Dto.Validators;
using Entities = Platformus.Content.Data.Entities;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Class"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class ClassValidator : AbstractValidator<Class>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code and slug are unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public ClassValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(c => c.Name).NotEmpty().MaximumLength(64);

    // A singleton has no list, so it has no plural name.
    this.RuleFor(c => c.PluralName).NotEmpty().When(c => !c.IsSingleton);
    this.RuleFor(c => c.PluralName).MaximumLength(64);
    this.RuleFor(c => c.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);
    this.RuleFor(c => c.Slug).NotEmpty().MaximumLength(64).Matches(Patterns.Slug);
    this.RuleFor(c => c.Icon).MaximumLength(64);
    this.RuleFor(c => c.Group).MaximumLength(64);

    if (uniquenessChecker != null)
    {
      this.RuleFor(c => c.Code)
        .MustAsync((@class, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Class>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != @class.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Code);

      this.RuleFor(c => c.Slug)
        .MustAsync((@class, slug, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Class>(e => e.Slug.ToLower() == (slug ?? string.Empty).ToLowerInvariant() && e.Id != @class.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Slug);
    }

    // The object of a singleton is opened from the menu only.
    this.RuleFor(c => c.IsShownInMenu).Equal(true).When(c => c.IsSingleton).WithMessage("A singleton class must be shown in the menu.");
    this.When(c => c.Members != null, () => {
      this.RuleForEach(c => c.Members!).SetValidator(new MemberValidator(validateClass: false));

      // The members saved with the class are checked against each other.
      this.RuleFor(c => c.Members!)
        .Must(members => AreUnique(members.Select(m => m.Code)))
        .WithMessage("The codes of the members must be unique.");
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(c => c.Id).NotEmpty();
    });
  }

  // The empty values are checked by the other rules.
  private static bool AreUnique(IEnumerable<string?> values)
  {
    List<string> nonEmptyValues = values.Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList();

    return nonEmptyValues.Distinct(StringComparer.OrdinalIgnoreCase).Count() == nonEmptyValues.Count;
  }
}
