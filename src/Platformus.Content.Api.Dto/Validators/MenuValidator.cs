// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Core.Api.Dto.Validators;
using Entities = Platformus.Content.Data.Entities;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Menu"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class MenuValidator : AbstractValidator<Menu>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public MenuValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(m => m.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(m => m.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);

    if (uniquenessChecker != null)
      this.RuleFor(m => m.Code)
        .MustAsync((menu, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Menu>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != menu.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(m => m.MaxDepth).InclusiveBetween(1, 10);
    this.When(m => m.MenuItems != null, () => {
      this.RuleForEach(m => m.MenuItems!).SetValidator(new MenuItemValidator(validateMenu: false));
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(m => m.Id).NotEmpty();
    });
  }
}
