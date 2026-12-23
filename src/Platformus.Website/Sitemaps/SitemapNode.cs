// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Sitemaps;

/// <summary>
/// Page of the site in the sitemap.
/// </summary>
/// <param name="Url">
/// URL of the page: a path of the site (e.g. "/about", without the culture, it's added for each one if the URLs start
/// with the cultures) or an absolute URL.
/// </param>
/// <param name="LastModified">Last change time (UTC), or <c>null</c> if it's unknown.</param>
public record SitemapNode(string Url, DateTime? LastModified = null);
