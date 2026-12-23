// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Rss;

/// <summary>
/// Provides the items of the RSS feeds. The objects are provided by <see cref="ObjectRssItemProvider"/>, the app adds
/// its own items (e.g. to a feed without a class) by registering another provider (e.g.
/// <c>services.AddScoped&lt;IRssItemProvider, MyRssItemProvider&gt;()</c>).
/// </summary>
public interface IRssItemProvider
{
  /// <summary>
  /// Returns the items of the feed (none if they aren't of this feed).
  /// </summary>
  /// <param name="feed">Feed.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Items.</returns>
  Task<IEnumerable<RssItem>> GetItemsAsync(RssFeed feed, CancellationToken cancellationToken = default);
}
