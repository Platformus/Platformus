// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website.Sitemaps;

/// <summary>
/// Provides the pages of the sitemap ("/sitemap.xml"). The pages of the objects are provided by
/// <see cref="ObjectSitemapNodeProvider"/>, the app adds its own ones (e.g. the search page) by registering another
/// provider (e.g. <c>services.AddScoped&lt;ISitemapNodeProvider, MySitemapNodeProvider&gt;()</c>).
/// </summary>
public interface ISitemapNodeProvider
{
  /// <summary>
  /// Returns the pages.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Pages.</returns>
  Task<IEnumerable<SitemapNode>> GetNodesAsync(CancellationToken cancellationToken = default);
}
