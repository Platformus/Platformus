// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Website.Sitemaps;

namespace Platformus.TestHost;

/// <summary>
/// Adds the search page of the app (it's not an object) to the sitemap.
/// </summary>
public class SearchSitemapNodeProvider : ISitemapNodeProvider
{
  /// <inheritdoc/>
  public Task<IEnumerable<SitemapNode>> GetNodesAsync(CancellationToken cancellationToken = default)
  {
    return Task.FromResult<IEnumerable<SitemapNode>>([new SitemapNode("/search")]);
  }
}
