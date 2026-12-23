// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Entities = Platformus.Core.Data.Entities;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Variable"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class VariableValidator : AbstractValidator<Variable>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public VariableValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(v => v.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(v => v.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code);

    // The code is unique within the configuration, so it's checked when the configuration is set (it's always set by
    // the admin panel).
    if (uniquenessChecker != null)
      this.RuleFor(v => v.Code)
        .MustAsync((variable, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Variable>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != variable.Id && e.ConfigurationId == variable.Configuration!.Id, cancellationToken))
        .When(v => v.Configuration != null)
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(v => v.Value).MaximumLength(1024);
    this.RuleFor(v => v.Position).GreaterThanOrEqualTo(0);

    this.RuleSet(RuleSetName.Create, () => {
      this.RuleFor(v => v.Configuration).NotNull().DependentRules(() => {
        this.RuleFor(v => v.Configuration!.Id).GreaterThan(0);
      });
    });

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(v => v.Id).NotEmpty();
    });
  }
}
