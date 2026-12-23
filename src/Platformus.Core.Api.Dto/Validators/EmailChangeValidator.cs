// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="EmailChange"/> DTOs.
/// </summary>
public class EmailChangeValidator : AbstractValidator<EmailChange>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public EmailChangeValidator()
  {
    this.RuleFor(ec => ec.Token).NotEmpty().MaximumLength(512);
  }
}
