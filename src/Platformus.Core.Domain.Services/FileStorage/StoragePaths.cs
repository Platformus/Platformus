// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// Paths of the storage: the ones of the content of the files (see <see cref="CreateFilepath"/>), and the service
/// directory of the processed images (the generated paths start with the year, so they can't clash with it).
/// </summary>
public static class StoragePaths
{
  /// <summary>
  /// Processed images (e.g. the resized ones). They can be deleted any time, as they are created again when they
  /// are needed.
  /// The processed images of a file are in the directory named as the content of the file, e.g.
  /// ".cache/2026/12/03/k3f9x2qa-photo.jpg/w300-h200-cover.jpg", so they are deleted together when the file is deleted.
  /// </summary>
  public const string Cache = ".cache";

  /// <summary>
  /// Creates the path of the content of an uploaded file: the date, the ID of the file, and the name, e.g.
  /// "2026/12/03/k3f9x2qa-red-sneakers.jpg". The dates keep the directories small, the ID makes the path unique, and
  /// the name shows what the file is.
  /// The path never changes, as the files are renamed and moved only in the file manager.
  /// </summary>
  /// <param name="fileId">ID of the file (see <c>FileIds</c>).</param>
  /// <param name="filename">Normalized name of the file (see <see cref="FilenameNormalizer"/>).</param>
  /// <param name="date">Date of the upload.</param>
  /// <returns>Path relative to the storage root.</returns>
  public static string CreateFilepath(string fileId, string filename, DateTime date)
  {
    return $"{GetDirectoryPath(date)}/{fileId}-{filename}";
  }

  /// <summary>
  /// Returns the path of the directory of the files uploaded on the date, e.g. "2026/12/03".
  /// </summary>
  /// <param name="date">Date of the upload.</param>
  /// <returns>Path relative to the storage root.</returns>
  public static string GetDirectoryPath(DateTime date)
  {
    return date.ToString("yyyy'/'MM'/'dd", CultureInfo.InvariantCulture);
  }
}
