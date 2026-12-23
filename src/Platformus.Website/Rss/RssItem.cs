// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Rss;

/// <summary>
/// Item of an RSS feed.
/// </summary>
/// <param name="Title">Title.</param>
/// <param name="Url">
/// URL: a path of the site (e.g. "/blog/first-flight", without the culture, the current one is added if the URLs start
/// with the cultures) or an absolute URL.
/// </param>
/// <param name="Published">Publication time (UTC).</param>
/// <param name="Description">Description, or <c>null</c>.</param>
public record RssItem(string Title, string Url, DateTime Published, string? Description = null);
