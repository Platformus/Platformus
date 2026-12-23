// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Rss;

/// <summary>
/// RSS feed of the site (see <see cref="WebsiteOptions.RssFeeds"/>), e.g. of the posts of a blog. Its items are the
/// published objects of the class (see <see cref="ObjectRssItemProvider"/>) and the ones of the app's providers (see
/// <see cref="IRssItemProvider"/>), the newest ones first.
/// </summary>
public class RssFeed
{
  /// <summary>
  /// Path of the feed (e.g. "/blog/rss.xml").
  /// </summary>
  public string Path { get; set; } = string.Empty;

  /// <summary>
  /// Title of the feed (e.g. "Space travel blog").
  /// </summary>
  public string Title { get; set; } = string.Empty;

  /// <summary>
  /// Description of the feed, or <c>null</c>.
  /// </summary>
  public string? Description { get; set; }

  /// <summary>
  /// Code of the class whose objects are the items (e.g. "Post"), or <c>null</c> if the items are provided by the app
  /// only. The titles of the items are the values of the title member, the links are the URLs.
  /// </summary>
  public string? ClassCode { get; set; }

  /// <summary>
  /// Code of the member whose values are the descriptions of the items (e.g. "Summary"), or <c>null</c>.
  /// </summary>
  public string? DescriptionMemberCode { get; set; }

  /// <summary>
  /// Maximum number of the items, 20 by default.
  /// </summary>
  public int MaxItems { get; set; } = 20;
}
