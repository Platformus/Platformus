// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Platformus.Core.Api.Caching;

/// <summary>
/// In-memory cache of the responses of the content API (e.g. the objects, menus, and forms), as most of the requests
/// are the same reads. The whole cache is cleared on any change of the content (by the events and the API changes, see
/// <see cref="ContentCacheFilter"/>): the changes are rare, and a response can include anything (e.g. the related
/// objects of other classes), so it's simpler and always correct.
/// The cache is local to a server, so several servers clear their own caches only (the expiration limits the time
/// the others show the old content).
/// </summary>
public class ContentCache : IDisposable
{
  private const string ExcludedItemKey = "Platformus.ContentCache.Excluded";

  private readonly ContentCacheOptions options;
  private readonly MemoryCache cache;
  private long version;

  /// <summary>
  /// Version of the content, changed by every clearing. A response is cached only if the content didn't change while it
  /// was created (see <see cref="Set"/>).
  /// </summary>
  public long Version => Interlocked.Read(ref this.version);

  /// <summary>
  /// Creates the cache.
  /// </summary>
  public ContentCache(IOptions<ContentCacheOptions> options)
  {
    this.options = options.Value;
    this.cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = this.options.SizeLimit });
  }

  /// <summary>
  /// Gets a cached response.
  /// </summary>
  /// <param name="key">Key of the request.</param>
  /// <param name="entry">Response, or null if it isn't cached.</param>
  /// <returns><c>true</c> if the response is cached.</returns>
  public bool TryGet(string key, out ContentCacheEntry? entry)
  {
    return this.cache.TryGetValue(key, out entry);
  }

  /// <summary>
  /// Caches a response, unless the content has changed since the request started (then it can be the old one).
  /// </summary>
  /// <param name="key">Key of the request.</param>
  /// <param name="entry">Response.</param>
  /// <param name="version">Version of the content when the request started.</param>
  public void Set(string key, ContentCacheEntry entry, long version)
  {
    if (version != this.Version) return;

    this.cache.Set(key, entry, new MemoryCacheEntryOptions { Size = entry.Body.Length + 1, AbsoluteExpirationRelativeToNow = this.options.Expiration });

    // The content could change while the response was being cached.
    if (version != this.Version)
      this.cache.Remove(key);
  }

  /// <summary>
  /// Clears the cache, e.g. after a change of the content made by the code of the app without the events.
  /// </summary>
  public void Clear()
  {
    Interlocked.Increment(ref this.version);
    this.cache.Clear();
  }

  /// <inheritdoc/>
  public void Dispose()
  {
    this.cache.Dispose();
    GC.SuppressFinalize(this);
  }

  /// <summary>
  /// Excludes the response of the request from the cache, as it depends on the user beyond the permissions the key has
  /// (e.g. on a policy of the app that checks its own claims), so it can't be given to the others.
  /// </summary>
  /// <param name="httpContext">HTTP context of the request.</param>
  public static void ExcludeResponse(HttpContext httpContext)
  {
    httpContext.Items[ExcludedItemKey] = true;
  }

  // Checks whether the response is excluded from the cache (see ExcludeResponse).
  internal static bool IsResponseExcluded(HttpContext httpContext)
  {
    return httpContext.Items.ContainsKey(ExcludedItemKey);
  }
}
