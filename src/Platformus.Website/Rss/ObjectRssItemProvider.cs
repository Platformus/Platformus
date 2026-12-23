// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;
using Platformus.Content.Shared;

namespace Platformus.Website.Rss;

/// <summary>
/// Provides the newest published objects of the class of the feed (see <see cref="RssFeed.ClassCode"/>) that have the
/// URLs: the titles are the values of the title member, the descriptions are the ones of
/// <see cref="RssFeed.DescriptionMemberCode"/>, in the current culture.
/// </summary>
public class ObjectRssItemProvider : IRssItemProvider
{
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;

  /// <summary>
  /// Creates the provider.
  /// </summary>
  public ObjectRssItemProvider(ClassCache classCache, ObjectService objectService)
  {
    this.classCache = classCache;
    this.objectService = objectService;
  }

  /// <inheritdoc/>
  /// <exception cref="InvalidOperationException">There is no such class, or it has no URL member.</exception>
  public async Task<IEnumerable<RssItem>> GetItemsAsync(RssFeed feed, CancellationToken cancellationToken = default)
  {
    if (feed.ClassCode == null)
      return [];

    Class @class = await this.classCache.GetAsync(new ClassFilter { Code = new StringFilter { Equals = feed.ClassCode } }, cancellationToken)
      ?? throw new InvalidOperationException($"The class '{feed.ClassCode}' of the RSS feed '{feed.Path}' is not found.");

    Member urlMember = @class.Members?.FirstOrDefault(m => m.MemberTypeId == MemberTypes.Url)
      ?? throw new InvalidOperationException($"The class '{feed.ClassCode}' of the RSS feed '{feed.Path}' has no URL member.");

    Member? titleMember = @class.Members?.FirstOrDefault(m => m.IsTitle) ?? @class.Members?.OrderBy(m => m.Position).FirstOrDefault(m => MemberTypes.CanBeTitle(m.MemberTypeId));
    ObjectFilter filter = new ObjectFilter { IsPublished = new BooleanFilter { Equals = true } };
    List<Dictionary<string, object?>> objects = await this.objectService.GetAllAsync(@class, filter, sort: "-Created", limit: feed.MaxItems, cancellationToken: cancellationToken);

    return objects
      .Where(r => r.GetValueOrDefault(urlMember.Code!) is string { Length: > 0 })
      .Select(r => new RssItem(
        (titleMember == null ? null : r.GetValueOrDefault(titleMember.Code!) as string) ?? string.Empty,
        (string)r[urlMember.Code!]!,
        (DateTime)r[ObjectFields.Created]!,
        feed.DescriptionMemberCode == null ? null : r.GetValueOrDefault(feed.DescriptionMemberCode) as string
      ));
  }
}
