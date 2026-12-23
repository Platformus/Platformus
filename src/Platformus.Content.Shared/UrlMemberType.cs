// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type whose values are the object URLs (e.g. "/about"). They are stored as the plain text ones, but they can't
/// differ per culture.
/// </summary>
public class UrlMemberType : TextMemberType
{
  /// <inheritdoc/>
  public override bool CanBeLocalizable => false;

  /// <inheritdoc/>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    PropertyValueError? error = base.Validate(value, parameters);

    if (error != null || value is not string url || string.IsNullOrWhiteSpace(url))
      return error;

    return IsUrl(url) ? null : new PropertyValueError(PropertyValueError.Url);
  }

  /// <summary>
  /// Checks whether a value is a valid URL of an object: a path that starts with a slash and doesn't end with one
  /// (except the root, "/"), without empty segments, whitespace, query string, or fragment (e.g. "/blog/first-flight").
  /// </summary>
  /// <param name="url">URL to check.</param>
  /// <returns><c>true</c> if the URL is valid.</returns>
  public static bool IsUrl(string url)
  {
    if (url == "/")
      return true;

    return url.StartsWith('/') && !url.EndsWith('/') && !url.Contains("//", StringComparison.Ordinal) && !url.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '?' or '#' or '\\');
  }
}
