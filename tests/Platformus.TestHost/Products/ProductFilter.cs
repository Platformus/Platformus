// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.TestHost.Products;

/// <summary>
/// Filter of the test products.
/// </summary>
public class ProductFilter : IFilter
{
  /// <summary>
  /// Product ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Product name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Price.
  /// </summary>
  public DecimalFilter? Price { get; set; }

  /// <summary>
  /// ID of the image file.
  /// </summary>
  public StringFilter? ImageId { get; set; }
}
