// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin;

/// <summary>
/// Parameters of the website in the admin panel (the "Website" configuration), for the links to the pages of the
/// objects with the URLs (see <see cref="Services.WebsiteUrlBuilder"/>). They must be the same as the ones of the
/// website (its "Website" configuration).
/// </summary>
public class WebsiteOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Website";

  /// <summary>
  /// URL of the website, empty by default (it's served by the application itself, as the admin panel). It's set if the
  /// website is a separate application (e.g. "https://www.app.com" for a frontend on Next.js).
  /// </summary>
  public string BaseUrl { get; set; } = string.Empty;

  /// <summary>
  /// Whether the URLs of the pages start with the culture (e.g. "/uk/about" for the object with the URL "/about"), as
  /// <c>Website:UseCultureSegment</c> of the website.
  /// </summary>
  public bool UseCultureSegment { get; set; }
}
