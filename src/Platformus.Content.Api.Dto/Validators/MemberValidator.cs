// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Validators.Abstractions;
using Platformus.Content.Shared;
using Platformus.Core.Api.Dto.Validators;
using Entities = Platformus.Content.Data.Entities;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="Member"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class MemberValidator : AbstractValidator<Member>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="uniquenessChecker">
  /// Checks that the code is unique. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  /// <param name="validateClass">
  /// Whether to validate the class reference. It's off when the DTO is validated as a part of the class.
  /// </param>
  public MemberValidator(IUniquenessChecker? uniquenessChecker = null, bool validateClass = true)
  {
    if (validateClass)
      this.RuleFor(m => m.Class).NotNull().DependentRules(() => {
        this.RuleFor(m => m.Class!.Id).GreaterThan(0);
      });

    this.RuleFor(m => m.Name).NotEmpty().MaximumLength(64);

    // The object fields (e.g. "created") are in the same objects as the members, so the members can't be named by them.
    this.RuleFor(m => m.Code).NotEmpty().MaximumLength(32).Matches(Patterns.Code)
      .Must(c => !ObjectFields.Contains(c)).WithMessage("The code is reserved for an object field.");

    // The code is unique within the class. A member saved with its class is checked by the class validator instead.
    if (uniquenessChecker != null && validateClass)
    {
      this.RuleFor(m => m.Code)
        .MustAsync((member, code, cancellationToken) => uniquenessChecker.IsUniqueAsync<Entities.Member>(e => e.Code.ToLower() == (code ?? string.Empty).ToLowerInvariant() && e.Id != member.Id && e.ClassId == member.Class!.Id, cancellationToken))
        .When(m => m.Class != null)
        .WithMessage(UniquenessMessages.Code);
    }
    // The types live in the code only, so the ID is checked against them (e.g. a type of a removed module is unknown).
    this.RuleFor(m => m.MemberTypeId).NotEmpty().DependentRules(() => {
      this.RuleFor(m => m.MemberTypeId).Must(id => MemberTypes.Get(id) != null).WithMessage("There is no such member type.");
    });

    // A flag the type doesn't support is an error rather than ignored, so a client knows it wasn't applied.
    this.RuleFor(m => m.IsLocalizable).Equal(false).When(m => !MemberTypes.CanBeLocalizable(m.MemberTypeId))
      .WithMessage("The member type can't be localizable.");

    this.RuleFor(m => m.IsTitle).Equal(false).When(m => !MemberTypes.CanBeTitle(m.MemberTypeId))
      .WithMessage("The member type can't be a title.");

    this.RuleFor(m => m.IsFilterable).Equal(false).When(m => !MemberTypes.IsFilterable(m.MemberTypeId))
      .WithMessage("The member type can't be filterable.");

    this.RuleFor(m => m.Position).GreaterThanOrEqualTo(0);

    this.RuleSet(RuleSetName.Edit, () => {
      this.RuleFor(m => m.Id).NotEmpty();
    });
  }
}
