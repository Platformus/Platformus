// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Models.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Models;

/// <summary>
/// File or folder of the file manager. The folders exist only in the database, and the content of a file is in the
/// storage by its own path that never changes (see <see cref="StorageFilepath"/>).
/// </summary>
public class File : IModel<Data.Entities.File, FileFilter>
{
  /// <summary>
  /// File or folder ID: a random code (e.g. "k3f9x2qa", see <c>FileIds</c>).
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
  /// Normalized name (e.g. "red-sneakers.jpg"), unique in the folder.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Whether it's private: a private file is delivered only by the signed links the API gives to the users who can view
  /// the files. The new files of a private folder are private.
  /// </summary>
  public bool IsPrivate { get; set; }

  /// <summary>
  /// Path of the file content in the storage (e.g. "2026/12/03/k3f9x2qa-red-sneakers.jpg"). It never changes, and it's
  /// never delivered. <c>null</c> for a folder.
  /// </summary>
  public string? StorageFilepath { get; set; }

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
  /// Creates an empty model.
  /// </summary>
  public File() { }

  /// <summary>
  /// Creates a model from the entity, mapping all related objects.
  /// </summary>
  public File(Data.Entities.File fileEntity) : this(fileEntity, mapLocalizedFiles: true) { }

  /// <summary>
  /// Creates a model from the entity. The <c>map*</c> flags skip related objects to avoid circular references.
  /// </summary>
  public File(Data.Entities.File fileEntity, bool mapLocalizedFiles = true)
  {
    this.Id = fileEntity.Id;
    this.Parent = fileEntity.ParentId == null ? null : fileEntity.Parent == null ? new File { Id = fileEntity.ParentId } : new File(fileEntity.Parent, mapLocalizedFiles: false);
    this.IsFolder = fileEntity.IsFolder;
    this.Name = fileEntity.Name;
    this.IsPrivate = fileEntity.IsPrivate;
    this.StorageFilepath = fileEntity.StorageFilepath;
    this.ContentType = fileEntity.ContentType;
    this.Size = fileEntity.Size;
    this.Created = fileEntity.Created;
    this.LocalizedFiles = mapLocalizedFiles ? fileEntity.LocalizedFiles?.Select(lf => new LocalizedFile(lf, mapFile: false)).ToList() : null;
  }

  /// <inheritdoc/>
  public Data.Entities.File ToEntity()
  {
    return new Data.Entities.File {
      Id = this.Id,
      ParentId = this.Parent?.Id,
      IsFolder = this.IsFolder,
      Name = this.Name!,
      IsPrivate = this.IsPrivate,
      StorageFilepath = this.StorageFilepath,
      ContentType = this.ContentType,
      Size = this.Size,
      Created = this.Created,
      LocalizedFiles = this.LocalizedFiles?.Select(lf => lf.ToEntity()).ToList()
    };
  }
}
