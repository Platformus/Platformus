// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// File localization for one culture (e.g. the alternative text of an image).
/// </summary>
public class LocalizedFile : IModel<Data.Entities.LocalizedFile, LocalizedFileFilter>
{
  /// <summary>
  /// Localized file.
  /// </summary>
  public File? File { get; set; }

  /// <summary>
  /// Culture of the localization.
  /// </summary>
  public Culture? Culture { get; set; }

  /// <summary>
  /// Alternative text of the image in this culture (e.g. for the "alt" attribute).
  /// </summary>
  public string? Alt { get; set; }

  /// <summary>
  /// Creates an empty model.
  /// </summary>
  public LocalizedFile() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public LocalizedFile(Data.Entities.LocalizedFile localizedFileEntity) : this(localizedFileEntity, mapFile: true, mapCulture: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public LocalizedFile(Data.Entities.LocalizedFile localizedFileEntity, bool mapFile = true, bool mapCulture = true)
  {
    this.File = mapFile ? localizedFileEntity.File == null ? new File { Id = localizedFileEntity.FileId } : new File(localizedFileEntity.File, mapLocalizedFiles: false) : null;
    this.Culture = mapCulture ? localizedFileEntity.Culture == null ? new Culture { Id = localizedFileEntity.CultureId } : new Culture(localizedFileEntity.Culture) : null;
    this.Alt = localizedFileEntity.Alt;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related objects are referenced by ID only.
  /// </remarks>
  public Data.Entities.LocalizedFile ToEntity()
  {
    return new Data.Entities.LocalizedFile {
      FileId = this.File?.Id!,
      CultureId = this.Culture!.Id,
      Alt = this.Alt
    };
  }
}
