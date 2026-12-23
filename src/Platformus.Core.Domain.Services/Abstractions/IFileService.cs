// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Domain.Services.Abstractions;
using Platformus.Core.Filters;
using File = Platformus.Core.Domain.Models.File;

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// Manages the files and folders of the file manager: their records in the database and the content of the files in the
/// storage. The folders exist only in the database, and the content of a file is in the storage by its own path that
/// never changes (see <see cref="File.StorageFilepath"/>), so the files and folders are renamed (and moved) only in the
/// database. The files are delivered by their IDs and names (e.g. "/files/k3f9x2qa/red-sneakers.jpg"), the private
/// ones only with the tokens. The names are normalized (see <see cref="Services.FileStorage.FilenameNormalizer"/>) and
/// unique in a folder.
/// A private folder makes its new files and folders private (they can be made public then), and a folder that becomes
/// private makes all its content private once (but a folder that becomes public doesn't make its content public).
/// The standard methods work this way too: <c>CreateAsync</c> creates a folder, <c>EditAsync</c> renames a file or
/// folder and changes whether it's private (its type and size can't be changed), and <c>DeleteAsync</c> deletes the
/// content too. The folder of the temporary files can't be changed or deleted.
/// </summary>
public interface IFileService : IService<string, File, FileFilter>
{
  /// <summary>
  /// Name of the hidden folder of the files that are uploaded but not saved yet (e.g. by an object form that isn't
  /// submitted). They are private, as they can be anyone's, and the abandoned ones are deleted (see
  /// <see cref="FileCleanupService"/>), so the other files can't be moved there, there are no folders inside it, and it
  /// can't be changed or deleted. It starts with a dot, so it can't clash with the normalized names.
  /// </summary>
  const string TempFolderName = ".temp";

  /// <summary>
  /// Uploads a file (if there is the content) or creates a folder (if there isn't). A number is added to the name of a
  /// file if it's taken (e.g. "photo-1.jpg"), so the files are never replaced, while the name of a folder must be free.
  /// </summary>
  /// <param name="file">
  /// The file or folder: the parent folder ID, the name (the name of a file is optional, it's "file" if it's empty),
  /// and whether it's private (it's private in a private folder anyway). The MIME type of a file is detected by the
  /// extension, and its size is taken from the content.
  /// </param>
  /// <param name="content">
  /// Content of the file (a seekable stream, e.g. of an uploaded file, from its current position), or <c>null</c> for a
  /// folder.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Created file or folder.</returns>
  /// <exception cref="FluentValidation.ValidationException">
  /// The parent folder doesn't exist, or the name of a folder is empty or taken, or a folder is created in the folder
  /// of the temporary files.
  /// </exception>
  /// <exception cref="ArgumentException">The content isn't a seekable stream.</exception>
  Task<File> CreateAsync(File file, Stream? content, CancellationToken cancellationToken = default);

  /// <summary>
  /// Moves a file into a folder, or into its subfolder by the path (e.g. "42" or "2026-12"), creating the missing
  /// subfolders (their names are normalized). The name of the file is kept, but a number is added to it if it's taken
  /// there. The file becomes private in a private folder, a temporary one is public in a public folder (it's private
  /// only till its folder is known), and another one keeps its privacy there.
  /// </summary>
  /// <param name="id">ID of the file.</param>
  /// <param name="folderId">ID of the folder, or <c>null</c> for the top level.</param>
  /// <param name="subfolderPath">Path of the subfolder, or an empty string for the folder itself.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Moved file, or <c>null</c> if there is no such one.</returns>
  /// <exception cref="FluentValidation.ValidationException">
  /// It's a folder, there is no such folder, the folder is the temporary one (or inside it), or the subfolder path is
  /// invalid.
  /// </exception>
  Task<File?> MoveAsync(string id, string? folderId, string subfolderPath, CancellationToken cancellationToken = default);

  /// <summary>
  /// Returns a folder by its path (e.g. "products/manuals"), creating the missing folders (their names are normalized).
  /// </summary>
  /// <param name="folderPath">Path of the folder (an empty string for the top level).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Folder, or <c>null</c> for the top level.</returns>
  /// <exception cref="FluentValidation.ValidationException">
  /// The folder path is invalid, or there is a file instead of a folder.
  /// </exception>
  Task<File?> GetOrCreateFolderAsync(string folderPath, CancellationToken cancellationToken = default);

  /// <summary>
  /// Returns the hidden private folder of the temporary files (see <see cref="TempFolderName"/>), creating it if
  /// needed. The files are uploaded there when their folder isn't known yet (e.g. it includes the ID of an object that
  /// isn't created yet), and they are moved from there when it's known.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Folder.</returns>
  Task<File> GetOrCreateTempFolderAsync(CancellationToken cancellationToken = default);
}
