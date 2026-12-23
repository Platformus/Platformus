// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Regular expressions of the codes.
/// </summary>
public static class Patterns
{
  /// <summary>
  /// Letters and digits, starting with a letter (e.g. "Smtp" or "publishedAt").
  /// </summary>
  public const string Code = "^[A-Za-z][A-Za-z0-9]*$";

  /// <summary>
  /// Lowercase letters and digits in words separated by hyphens, a segment of a URL (e.g. "news-articles").
  /// </summary>
  public const string Slug = "^[a-z0-9]+(-[a-z0-9]+)*$";

  /// <summary>
  /// Codes separated by dots (e.g. "Access.View").
  /// </summary>
  public const string PermissionCode = @"^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z][A-Za-z0-9]*)*$";
}
