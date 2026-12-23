// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Services;

namespace Platformus.Website.Sitemaps;

/// <summary>
/// Provides the pages of the published objects with the URLs (except the ones of
/// <see cref="WebsiteOptions.ExcludedClasses"/>), with their last change times.
/// </summary>
public class ObjectSitemapNodeProvider : ISitemapNodeProvider
{
  private readonly ObjectService objectService;
  private readonly WebsiteOptions options;

  /// <summary>
  /// Creates the provider.
  /// </summary>
  public ObjectSitemapNodeProvider(ObjectService objectService, IOptions<WebsiteOptions> options)
  {
    this.objectService = objectService;
    this.options = options.Value;
  }

  /// <inheritdoc/>
  public async Task<IEnumerable<SitemapNode>> GetNodesAsync(CancellationToken cancellationToken = default)
  {
    List<ObjectUrl> urls = await this.objectService.GetPublishedUrlsAsync(this.options.ExcludedClasses, cancellationToken);

    return urls.Select(u => new SitemapNode(u.Url, u.Modified));
  }
}
