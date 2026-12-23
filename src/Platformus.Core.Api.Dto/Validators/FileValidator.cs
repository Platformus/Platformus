// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Validates the <see cref="File"/> DTOs, both in the API and in the admin panel forms.
/// The name is checked by the service, as it's normalized first.
/// </summary>
public class FileValidator : AbstractValidator<File>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public FileValidator()
  {
    this.When(f => f.LocalizedFiles != null, () => {
      this.RuleForEach(f => f.LocalizedFiles!).SetValidator(new LocalizedFileValidator());
    });
  }
}
