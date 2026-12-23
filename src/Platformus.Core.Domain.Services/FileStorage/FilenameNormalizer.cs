// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;

namespace Platformus.Core.Domain.Services.FileStorage;

/// <summary>
/// Normalizes the names of the files and folders, so they are the same in the storage and in the URLs on any system:
/// lowercase (the file systems differ in the case sensitivity), with hyphens instead of the spaces, without the
/// characters that are invalid in the file names or special in the URLs, without the invisible ones, and in the Unicode
/// normalization form C (e.g. macOS sends "й" as "и" with a separate breve).
/// The letters of any language are kept (e.g. "Фото товару.JPG" becomes "фото-товару.jpg").
/// </summary>
public static class FilenameNormalizer
{
  /// <summary>
  /// Maximum length of a name (a longer one is shortened, keeping the extension).
  /// </summary>
  public const int MaxLength = 128;

  private static readonly char[] InvalidChars = [.. Path.GetInvalidFileNameChars(), '/', '\\', ':', '*', '?', '"', '<', '>', '|', '#', '%'];

  /// <summary>
  /// Returns the normalized name.
  /// </summary>
  /// <param name="name">
  /// The name (it can come with the directories, e.g. some browsers send the full paths of the uploaded files).
  /// </param>
  /// <returns>Normalized name, or an empty string if nothing is left of it.</returns>
  public static string Normalize(string? name)
  {
    name = (name ?? string.Empty).Replace('\\', '/').Split('/').Last();

    // The broken characters (the lone surrogates) are replaced (by the replacement character) before the normalization,
    // as it fails on them.
    name = string.Concat(name.EnumerateRunes()).Normalize(NormalizationForm.FormC).ToLowerInvariant();

    StringBuilder result = new StringBuilder();

    // The characters are processed as the Unicode code points, so the ones outside of the basic plane (e.g. emoji) are
    // kept whole.
    foreach (Rune rune in name.EnumerateRunes())
    {
      // The invisible characters are removed, as they can disguise the name (e.g. the right-to-left override shows
      // "cv\u202Efdp.exe" as "cvexe.pdf"), as well as the broken ones (see above).
      if (IsInvisible(rune)) continue;

      string normalizedChar = Rune.IsWhiteSpace(rune) || Rune.IsControl(rune) || (rune.IsBmp && InvalidChars.Contains((char)rune.Value)) ? "-" : rune.ToString();

      // The repeated hyphens are merged (e.g. "a - b" becomes "a-b").
      if (normalizedChar == "-" && result.Length != 0 && result[^1] == '-') continue;

      result.Append(normalizedChar);
    }

    // The leading dots are removed too, so a name can't hide a file (e.g. ".htaccess") or point to the service
    // directories (e.g. ".cache").
    string normalizedName = result.ToString().Replace("-.", ".").Trim('-', '.');

    if (normalizedName.Length > MaxLength)
    {
      string extension = Path.GetExtension(normalizedName);

      if (extension.Length >= MaxLength)
        extension = string.Empty;

      normalizedName = normalizedName[..(MaxLength - extension.Length)].TrimEnd('-', '.') + extension;
    }

    return normalizedName;
  }

  // Checks whether the character is invisible (a format one, e.g. a zero-width space or a direction override), a
  // private-use or unassigned one, or a broken one (a lone surrogate is enumerated as the replacement character).
  private static bool IsInvisible(Rune rune)
  {
    return rune == Rune.ReplacementChar || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned;
  }
}
