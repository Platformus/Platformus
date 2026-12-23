// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Platformus.Content.Shared;

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="ClassApiMethod"/> DTOs, both in the API and in the admin panel forms.
/// </summary>
public class ClassApiMethodValidator : AbstractValidator<ClassApiMethod>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  /// <param name="policyNameChecker">
  /// Checks that the policy exists. It's available on the server only, so the admin panel doesn't check it.
  /// </param>
  public ClassApiMethodValidator(IPolicyNameChecker? policyNameChecker = null)
  {
    this.RuleFor(cam => cam.Class).NotNull().DependentRules(() => {
      this.RuleFor(cam => cam.Class!.Id).GreaterThan(0);
    });

    this.RuleFor(cam => cam.Method).NotEmpty().Must(m => ApiMethods.All.Contains(m));
    this.RuleFor(cam => cam.PolicyName).MaximumLength(64);

    if (policyNameChecker != null)
      this.RuleFor(cam => cam.PolicyName)
        .MustAsync((policyName, cancellationToken) => policyNameChecker.ExistsAsync(policyName!.Trim()))
        .When(cam => !string.IsNullOrWhiteSpace(cam.PolicyName))
        .WithMessage("There is no policy with this name.");
  }
}
