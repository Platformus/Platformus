// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Parameters of the files in the admin panel (the "Files" configuration): the upload limit.
/// </summary>
public class FilesOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Files";

  /// <summary>
  /// Maximum size of an uploaded file in bytes (100 MB by default). It must be the same as the one of the API
  /// (<c>FileStorage:MaxFileSize</c>), so the larger files aren't uploaded just to be rejected.
  /// </summary>
  public long MaxFileSize { get; set; } = 100 * 1024 * 1024;
}
