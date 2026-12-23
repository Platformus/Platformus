// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.TestHost.Products;

/// <summary>
/// Validator of the test product.
/// </summary>
public class ProductDtoValidator : AbstractValidator<ProductDto>
{
  /// <summary>
  /// Creates the validator.
  /// </summary>
  public ProductDtoValidator()
  {
    this.RuleFor(p => p.Name).NotEmpty().MaximumLength(128);
    this.RuleFor(p => p.Price).GreaterThanOrEqualTo(0);
  }
}
