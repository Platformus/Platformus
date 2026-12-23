// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace Platformus.Website;

// URLs of the site: the cultures are added to them if they start with the cultures (see
// WebsiteOptions.UseCultureSegment), and they are made absolute for the sitemap and the feeds.
internal static class WebsiteUrls
{
  // Adds the current culture to the URL if the URLs start with the cultures.
  public static string AddCurrentCulture(string url, WebsiteOptions options)
  {
    return options.UseCultureSegment ? AddCulture(url, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) : url;
  }

  // Adds the culture to the path of the site, e.g. "/about" becomes "/uk/about" and "/" becomes "/uk". The external
  // URLs (e.g. "https://..." or "//cdn...") are kept.
  public static string AddCulture(string url, string cultureId)
  {
    if (!url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
      return url;

    return url == "/" ? $"/{cultureId}" : $"/{cultureId}{url}";
  }

  // Makes the path of the site absolute (e.g. "https://spacetravel.test/about"), the absolute URLs are kept.
  public static string ToAbsolute(HttpContext httpContext, string url)
  {
    if (!url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
      return url;

    HttpRequest request = httpContext.Request;

    return $"{request.Scheme}://{request.Host}{request.PathBase}{url}";
  }
}
