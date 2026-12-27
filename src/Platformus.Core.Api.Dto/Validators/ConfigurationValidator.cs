// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Core.Shared;
using Entities = Platformus.Core.Data.Entities;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Configuration"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class ConfigurationValidator : AbstractValidator<Configuration>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public ConfigurationValidator(IUniquenessChecker? uniquenessChecker = null)
  {
    this.RuleFor(c => c.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(c => c.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code)
      .Must(c => !ProtectedSections.Contains(c)).WithMessage("This section can't be set in the admin panel, only in the settings of the server.");

    if (uniquenessChecker != null)
      this.RuleFor(c => c.Code)
        .MustAsync((configuration, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Configuration>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != configuration.Id, cancellationToken))
        .WithMessage(UniquenessMessages.Code);

    this.RuleFor(c => c.Position).GreaterThanOrEqualTo(0);

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(c => c.Id).NotEmpty();
    });
  }
}
