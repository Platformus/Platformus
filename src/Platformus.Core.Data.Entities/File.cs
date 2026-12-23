// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Entities.Abstractions;

namespace Platformus.Core.Data.Entities;

/// <summary>
/// File or folder of the file manager. The folders exist only in the database, and the content of a file is in the
/// storage by its own path that never changes (see <see cref="StorageFilepath"/>), so renaming or moving a file or
/// folder changes only its record. A file is delivered by its ID and name (e.g. "/files/k3f9x2qa/red-sneakers.jpg").
/// </summary>
public class File : IEntity<string>
{
  /// <summary>
  /// File or folder ID: a random code of 8 lowercase letters and digits (e.g. "k3f9x2qa"), so the files can't be found
  /// by trying the IDs one by one.
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// ID of the parent folder, or <c>null</c> on the top level.
  /// </summary>
  public string? ParentId { get; set; }

  /// <summary>
  /// Whether this is a folder rather than a file.
  /// </summary>
  public bool IsFolder { get; set; }

  /// <summary>
  /// Normalized name (e.g. "red-sneakers.jpg"), unique in the folder. It's the last segment of the URL of a file.
  /// </summary>
  public string Name { get; set; } = null!;

  /// <summary>
  /// Whether it's private: a private file is delivered only by the signed links the API gives to the users who can view
  /// the files (see <c>FileTokenService</c>). The new files of a private folder are private.
  /// </summary>
  public bool IsPrivate { get; set; }

  /// <summary>
  /// Path of the file content in the storage (e.g. "2026/12/03/k3f9x2qa-red-sneakers.jpg"): the date it's uploaded, the
  /// ID, and the name it's uploaded with. It never changes (even if the file is renamed), and it's never delivered or
  /// taken from the requests. <c>null</c> for a folder.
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
  /// Parent folder, or <c>null</c> on the top level.
  /// </summary>
  public virtual File? Parent { get; set; }

  /// <summary>
  /// Localizations (e.g. the alternative texts of an image).
  /// </summary>
  public virtual ICollection<LocalizedFile>? LocalizedFiles { get; set; }
}
