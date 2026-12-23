// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// File or folder of the file manager. The content of a file is in the storage, this holds its metadata and URL.
/// The files are uploaded and the folders are created by the custom action (with the content), so there is no standard POST.
/// The PUT renames a file or folder, changes whether it's private, and replaces the localizations if they are set (the
/// other values are set by the server).
/// </summary>
[Magicalized("/api/v1/files", HttpMethod.Get, HttpMethod.Put, HttpMethod.Delete)]
[AuthorizedOnly($"{nameof(File)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(File)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(File)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class File : IDto<Domain.Models.File>
{
  /// <summary>
  /// File or folder ID: a random code (e.g. "k3f9x2qa").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Parent folder, or <c>null</c> on the top level.
  /// </summary>
  public File? Parent { get; set; }

  /// <summary>
  /// Whether this is a folder rather than a file.
  /// </summary>
  public bool IsFolder { get; set; }

  /// <summary>
  /// Normalized name (e.g. "red-sneakers.jpg"), unique in the folder. It's the last segment of <see cref="Url"/>.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Whether it's private: a private file is delivered only by <see cref="Url"/> with the token, so it's closed for the
  /// visitors. The new files of a private folder are private, and a folder that becomes private makes all its content
  /// private (once, the files can be made public then).
  /// </summary>
  public bool IsPrivate { get; set; }

  /// <summary>
  /// MIME type (e.g. "image/jpeg").
  /// </summary>
  public string? ContentType { get; set; }

  /// <summary>
  /// Size in bytes.
  /// </summary>
  public long Size { get; set; }

  /// <summary>
  /// Creation time (UTC).
  /// </summary>
  public DateTime Created { get; set; }

  /// <summary>
  /// Localizations (e.g. the alternative texts of an image).
  /// </summary>
  public IEnumerable<LocalizedFile>? LocalizedFiles { get; set; }

  /// <summary>
  /// Absolute URL of a file (e.g. "https://example.com/files/k3f9x2qa/red-sneakers.jpg"), with the token if it's
  /// private (e.g. "...?token=..."). It's set by the API when the file is returned (the private files have it only for
  /// the users who can view the files), it's <c>null</c> for a folder. It isn't saved.
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public File() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public File(Domain.Models.File fileModel)
  {
    this.Id = fileModel.Id;
    this.Parent = fileModel.Parent == null ? null : new File(fileModel.Parent);
    this.IsFolder = fileModel.IsFolder;
    this.Name = fileModel.Name;
    this.IsPrivate = fileModel.IsPrivate;
    this.ContentType = fileModel.ContentType;
    this.Size = fileModel.Size;
    this.Created = fileModel.Created;
    this.LocalizedFiles = fileModel.LocalizedFiles?.Select(lf => new LocalizedFile(lf)).ToList();
  }

  /// <inheritdoc/>
  public Domain.Models.File ToModel()
  {
    return new Domain.Models.File {
      Id = this.Id,
      Parent = this.Parent?.ToModel(),
      IsFolder = this.IsFolder,
      Name = this.Name,
      IsPrivate = this.IsPrivate,
      ContentType = this.ContentType,
      Size = this.Size,
      Created = this.Created,
      LocalizedFiles = this.LocalizedFiles?.Select(lf => lf.ToModel())
    };
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedFiles"/> if it is missing.
  /// </summary>
  public LocalizedFile Localized(string cultureId)
  {
    LocalizedFile? localizedFile = this.LocalizedFiles?.FirstOrDefault(lf => lf.Culture?.Id == cultureId);

    if (localizedFile != null)
      return localizedFile;

    localizedFile = new LocalizedFile { Culture = new Culture { Id = cultureId } };
    this.LocalizedFiles = (this.LocalizedFiles ?? Enumerable.Empty<LocalizedFile>()).Append(localizedFile).ToList();
    return localizedFile;
  }
}
