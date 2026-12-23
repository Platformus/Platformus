// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Platformus.Core.Shared.Extensions;

/// <summary>
/// Case conversions of the identifiers and the identifiers made from the names.
/// </summary>
public static partial class StringExtensions
{
  private static readonly char[] Apostrophes = ['\'', '’', 'ʼ'];

  /// <summary>
  /// Converts "PublishedAt" to "publishedAt" (and "SEOTitle" to "seoTitle") as the JSON serializer names the properties,
  /// so the names match the ones of the DTOs.
  /// </summary>
  /// <param name="value">Value to convert.</param>
  /// <returns>Converted value.</returns>
  public static string ToCamelCase(this string value)
  {
    return JsonNamingPolicy.CamelCase.ConvertName(value);
  }

  /// <summary>
  /// Converts "publishedAt" to "PublishedAt".
  /// </summary>
  /// <param name="value">Value to convert.</param>
  /// <returns>Converted value.</returns>
  public static string ToPascalCase(this string value)
  {
    return value.Length == 0 ? value : char.ToUpperInvariant(value[0]) + value[1..];
  }

  /// <summary>
  /// Converts "NewsArticle" to "news-article" (and "SEOTitle" to "seo-title").
  /// </summary>
  /// <param name="value">Value to convert.</param>
  /// <returns>Converted value.</returns>
  public static string ToKebabCase(this string value)
  {
    return HumpRegex().Replace(value, "-").ToLowerInvariant();
  }

  /// <summary>
  /// Converts a name to a code (e.g. "News article" to "NewsArticle"), see <see cref="GetWords"/>. The digits at the
  /// start are skipped, as a code starts with a letter.
  /// </summary>
  /// <param name="value">Value to convert.</param>
  /// <returns>Converted value, empty if the name has other letters than the Latin ones or has no letters.</returns>
  public static string ToCode(this string value)
  {
    return string.Concat(GetWords(value).Select(w => char.ToUpperInvariant(w[0]) + w[1..])).TrimStart("0123456789".ToCharArray());
  }

  /// <summary>
  /// Converts a name to a slug (e.g. "News articles" to "news-articles", "Top 10 places" to "top-10-places"), see
  /// <see cref="GetWords"/>. Unlike a code, a slug can start with a digit (e.g. "10 places" to "10-places").
  /// </summary>
  /// <param name="value">Value to convert.</param>
  /// <returns>Converted value, empty if the name has other letters than the Latin ones.</returns>
  public static string ToSlug(this string value)
  {
    return string.Join('-', GetWords(value).Select(w => w.ToKebabCase()));
  }

  // Splits the value to the words of the Latin letters and digits: the apostrophes are skipped (e.g. "Today's news" to
  // "Todays" and "news"), and the other characters separate the words. A value with other letters (e.g. Cyrillic) has
  // no words, as it's transliterated by a person.
  private static IEnumerable<string> GetWords(string value)
  {
    if (value.Any(c => char.IsLetter(c) && !char.IsAsciiLetter(c)))
      return [];

    return NonWordRegex().Split(string.Concat(value.Where(c => !Apostrophes.Contains(c)))).Where(w => w.Length != 0);
  }

  [GeneratedRegex("[^A-Za-z0-9]+")]
  private static partial Regex NonWordRegex();

  // The boundaries of the words written together (e.g. "NewsArticle" or "SEOTitle").
  [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
  private static partial Regex HumpRegex();
}
