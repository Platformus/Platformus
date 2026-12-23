// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="LocalizedFile"/> DTOs as a part of the file.
/// </summary>
public class LocalizedFileValidator : AbstractValidator<LocalizedFile>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public LocalizedFileValidator()
  {
    this.RuleFor(lf => lf.Culture).NotNull().DependentRules(() => {
      this.RuleFor(lf => lf.Culture!.Id).NotEmpty().Length(2, 2);
    });

    this.RuleFor(lf => lf.Alt).MaximumLength(256);
  }
}
