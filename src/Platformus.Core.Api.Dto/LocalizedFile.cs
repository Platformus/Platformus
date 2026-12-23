// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// File localization for one culture (e.g. the alternative text of an image).
/// It has no API of its own, the localizations are saved with the file.
/// </summary>
public class LocalizedFile : IDto<Domain.Models.LocalizedFile>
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
  /// Creates an empty DTO.
  /// </summary>
  public LocalizedFile() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public LocalizedFile(Domain.Models.LocalizedFile localizedFileModel)
  {
    this.File = localizedFileModel.File == null ? null : new File(localizedFileModel.File);
    this.Culture = localizedFileModel.Culture == null ? null : new Culture(localizedFileModel.Culture);
    this.Alt = localizedFileModel.Alt;
  }

  /// <inheritdoc/>
  public Domain.Models.LocalizedFile ToModel()
  {
    return new Domain.Models.LocalizedFile {
      File = this.File?.ToModel(),
      Culture = this.Culture?.ToModel(),
      Alt = this.Alt
    };
  }
}
