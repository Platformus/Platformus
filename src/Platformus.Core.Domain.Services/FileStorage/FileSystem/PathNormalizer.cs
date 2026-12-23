// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.FileStorage;

namespace Platformus.Core.Domain.Services.FileStorage.FileSystem;

/// <summary>
/// Normalizes and validates storage paths, protecting against the paths that point outside the storage.
/// </summary>
public static class PathNormalizer
{
  // The Windows paths are case-insensitive.
  private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

  /// <summary>
  /// Normalizes a relative path: any separators, no leading or trailing ones, no "." segments.
  /// </summary>
  /// <param name="path">Relative path.</param>
  /// <returns>Path with the platform separators.</returns>
  /// <exception cref="InvalidPathException">The path contains ".." segments.</exception>
  public static string Normalize(string path)
  {
    string[] segments = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).Where(s => s != ".").ToArray();

    if (segments.Contains(".."))
      throw new InvalidPathException($"The path '{path}' can't contain the '..' segments.");

    return Path.Combine(segments);
  }

  /// <summary>
  /// Gets the full path of the storage root without a trailing separator.
  /// </summary>
  /// <param name="rootPath">Root path, can be relative to the current directory.</param>
  /// <returns>Full root path.</returns>
  public static string GetRootPath(string rootPath)
  {
    return Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
  }

  /// <summary>
  /// Checks that a filename can't point to another directory: no directory separators or invalid characters, not "." or "..".
  /// </summary>
  /// <param name="filename">Filename to check.</param>
  /// <exception cref="InvalidPathException">The filename is invalid.</exception>
  public static void ValidateFilename(string filename)
  {
    if (filename == "." || filename == ".." || filename.IndexOfAny(['/', '\\']) != -1 || filename.IndexOfAny(Path.GetInvalidFileNameChars()) != -1)
      throw new InvalidPathException($"The filename '{filename}' is invalid.");
  }

  /// <summary>
  /// Combines the storage root with relative paths and checks that the result is inside the root.
  /// It's the final protection against the paths that point outside the storage (e.g. absolute ones).
  /// </summary>
  /// <param name="rootPath">Full storage root path (see <see cref="GetRootPath"/>).</param>
  /// <param name="paths">Relative paths to append.</param>
  /// <returns>Full path.</returns>
  /// <exception cref="InvalidPathException">The result is outside the root.</exception>
  public static string Combine(string rootPath, params string[] paths)
  {
    string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine([rootPath, .. paths])));

    if (!fullPath.Equals(rootPath, PathComparison) && !fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, PathComparison))
      throw new InvalidPathException($"The path '{Path.Combine(paths)}' is outside the storage.");

    return fullPath;
  }
}
