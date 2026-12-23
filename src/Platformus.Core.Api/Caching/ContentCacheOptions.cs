// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Caching;

/// <summary>
/// Options of the content cache (see <see cref="ContentCache"/>).
/// The modules add their paths (e.g. the objects, menus, and forms), the app can add its own ones or turn the cache off
/// (e.g. <c>services.Configure&lt;ContentCacheOptions&gt;(options =&gt; options.CachedPaths.Add("/api/v1/products"))</c>).
/// </summary>
public class ContentCacheOptions
{
  /// <summary>
  /// Whether the responses are cached and have the ETags.
  /// </summary>
  public bool IsEnabled { get; set; } = true;

  /// <summary>
  /// Paths whose GET responses are cached, with the nested ones (e.g. "/api/v1/menus" for "/api/v1/menus/3" too).
  /// </summary>
  public List<string> CachedPaths { get; } = [];

  /// <summary>
  /// Time a response is cached for at most. The cache is cleared by the events of the changes anyway, so it's a safety
  /// net (e.g. for the changes made directly in the database or by a service without the events).
  /// </summary>
  public TimeSpan Expiration { get; set; } = TimeSpan.FromMinutes(10);

  /// <summary>
  /// Total size of the cached responses in bytes. The least used ones are removed when it's reached.
  /// </summary>
  public long SizeLimit { get; set; } = 64 * 1024 * 1024;

  /// <summary>
  /// Maximum size of a cached response in bytes. The larger ones have the ETags but aren't cached.
  /// </summary>
  public long MaxResponseSize { get; set; } = 1024 * 1024;
}
