// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using File = Platformus.Core.Api.Dto.File;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.TestHost.Products;

/// <summary>
/// DTO of the test product, served at "/api/v1/products" with the standard API.
/// </summary>
[Magicalized("/api/v1/products")]
[AuthorizedOnly($"{nameof(ProductDto)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(ProductDto)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(ProductDto)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(ProductDto)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(ProductDto)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class ProductDto : IDto<ProductModel>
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
  /// Creates an empty DTO.
  /// </summary>
  public ProductDto() { }

  /// <summary>
  /// Creates the DTO from the model.
  /// </summary>
  public ProductDto(ProductModel productModel)
  {
    this.Id = productModel.Id;
    this.Name = productModel.Name;
    this.Price = productModel.Price;
    this.ImageId = productModel.ImageId;
    this.Image = productModel.Image == null ? null : new File(productModel.Image);
  }

  /// <inheritdoc/>
  public ProductModel ToModel()
  {
    return new ProductModel {
      Id = this.Id,
      Name = this.Name,
      Price = this.Price,
      ImageId = this.ImageId
    };
  }
}
