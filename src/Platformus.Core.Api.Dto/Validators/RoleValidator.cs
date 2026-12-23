// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Entities = Platformus.Core.Data.Entities;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Role"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class RoleValidator : AbstractValidator<Role>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public RoleValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(r => r.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(r => r.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);

    if (uniquenessChecker != null)
      this.RuleFor(r => r.Code)
        .MustAsync((role, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Role>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != role.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(r => r.Position).GreaterThanOrEqualTo(0);

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(r => r.Id).NotEmpty();
    });
  }
}
