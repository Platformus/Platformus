// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Entities = Platformus.Core.Data.Entities;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Culture"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class CultureValidator : AbstractValidator<Culture>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the ID is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public CultureValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(c => c.Id).NotEmpty().Length(2, 2);
    this.RuleFor(c => c.Name).NotEmpty().MaximumLength(64);

    // The ID is the key (e.g. "en"), so it's checked when a culture is created only.
    if (uniquenessChecker != null)
      this.RuleSet(RuleSetName.Create, () => {
        this.RuleFor(c => c.Id)
          .MustAsync((id, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Culture>(e => e.Id == id, cancellationToken))
          .WithMessage(UniquenessMessages.Id);
      });
  }
}
