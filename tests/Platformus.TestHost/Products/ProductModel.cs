// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using File = Platformus.Core.Domain.Models.File;

namespace Platformus.TestHost.Products;

/// <summary>
/// Model of the test product.
/// </summary>
public class ProductModel : IModel<ProductEntity, ProductFilter>
{
  /// <summary>
  /// Product ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Product name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Price.
  /// </summary>
  public decimal Price { get; set; }

  /// <summary>
  /// ID of the image file.
  /// </summary>
  public string? ImageId { get; set; }

  /// <summary>
  /// Image file (if it's included).
  /// </summary>
  public File? Image { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public ProductModel() { }

  /// <summary>
  /// Creates the model from the entity.
  /// </summary>
  public ProductModel(ProductEntity productEntity)
  {
    this.Id = productEntity.Id;
    this.Name = productEntity.Name;
    this.Price = productEntity.Price;
    this.ImageId = productEntity.ImageId;
    this.Image = productEntity.Image == null ? null : new File(productEntity.Image);
  }

  /// <inheritdoc/>
  public ProductEntity ToEntity()
  {
    return new ProductEntity {
      Id = this.Id,
      Name = this.Name!,
      Price = this.Price,
      ImageId = this.ImageId
    };
  }
}
