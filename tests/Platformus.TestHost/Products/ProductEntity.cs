// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.TestHost.Products;

/// <summary>
/// Test entity of an app (a code-first entity with an image of the file manager).
/// </summary>
public class ProductEntity : IEntity<int>
{
  /// <summary>
  /// Product ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Product name.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Price.
  /// </summary>
  public decimal Price { get; set; }

  /// <summary>
  /// ID of the image file.
  /// </summary>
  public string? ImageId { get; set; }

  /// <summary>
  /// Image file (if it's loaded).
  /// </summary>
  public virtual Core.Data.Entities.File? Image { get; set; }
}
