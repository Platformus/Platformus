// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using PlatformusClaimTypes = Platformus.Core.Shared.ClaimTypes;

namespace Platformus.Core.Api.Caching;

/// <summary>
/// Caches the GET responses of the content API (see <see cref="ContentCacheOptions.CachedPaths"/>) and adds the ETags
/// to them, so a client that has the response gets 304 Not Modified without the body. The cache is cleared by the
/// events of the changes (see <see cref="ContentCacheEventHandler"/>), so the models of the cached content must be
/// changed by the services that publish them (see <c>EventPublishingService</c>).
/// It's a resource filter, so it runs after the authorization: the cached responses are returned only to the users who
/// can get them, and a response is cached for the users with the same permissions (e.g. the drafts are visible to the
/// ones who can manage the objects only).
/// </summary>
public class ContentCacheFilter : IAsyncResourceFilter
{
  // The headers of a cached response are set by the filter or the server, the other ones (e.g. the paging) are cached.
  private static readonly HashSet<string> UncachedHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
  {
    HeaderNames.ContentType, HeaderNames.ContentLength, HeaderNames.Date, HeaderNames.Server, HeaderNames.TransferEncoding,
    HeaderNames.SetCookie, HeaderNames.ETag, HeaderNames.CacheControl, HeaderNames.Vary
  };

  private readonly ContentCache cache;
  private readonly ContentCacheOptions options;

  /// <summary>
  /// Creates the filter.
  /// </summary>
  public ContentCacheFilter(ContentCache cache, IOptions<ContentCacheOptions> options)
  {
    this.cache = cache;
    this.options = options.Value;
  }

  /// <inheritdoc/>
  public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
  {
    HttpRequest request = context.HttpContext.Request;

    if (!this.options.IsEnabled)
    {
      await next();
      return;
    }

    if (HttpMethods.IsGet(request.Method) && IsInPaths(request.Path, this.options.CachedPaths))
    {
      await this.ExecuteCachedAsync(context, next);
      return;
    }

    await next();
  }

  private async Task ExecuteCachedAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
  {
    HttpContext httpContext = context.HttpContext;
    string key = GetKey(httpContext);

    if (this.cache.TryGet(key, out ContentCacheEntry? cachedEntry))
    {
      // The action isn't executed, the cached response is the result.
      context.Result = new ContentCacheResult(cachedEntry!);
      return;
    }

    long version = this.cache.Version;
    HttpResponse response = httpContext.Response;
    Stream body = response.Body;
    using MemoryStream buffer = new MemoryStream();
    ResourceExecutedContext executedContext;

    // The response is buffered to be cached and to get its ETag.
    response.Body = buffer;

    try
    {
      executedContext = await next();
    }

    finally
    {
      response.Body = body;
    }

    byte[] content = buffer.ToArray();

    if (executedContext.Exception != null && !executedContext.ExceptionHandled) return;

    if (response.StatusCode == StatusCodes.Status200OK)
    {
      ContentCacheEntry entry = new ContentCacheEntry(
        response.ContentType,
        content,
        response.Headers.Where(h => !UncachedHeaders.Contains(h.Key)).Select(h => KeyValuePair.Create(h.Key, h.Value.ToString())).ToList(),
        GetETag(content)
      );

      if (content.Length <= this.options.MaxResponseSize && !ContentCache.IsResponseExcluded(httpContext))
        this.cache.Set(key, entry, version);

      if (ContentCacheResult.WriteHeaders(httpContext, entry)) return;
    }

    response.ContentLength = content.Length;
    await body.WriteAsync(content, httpContext.RequestAborted);
  }

  // The response depends on the request (the path and the query, e.g. the filters), the culture (the localizable
  // values in the current one), and the permissions of the user (e.g. the drafts), so they are the key. The values are
  // escaped one by one, so a repeated parameter ("id.in=1&id.in=2") differs from a value with a comma ("id.in=1,2").
  private static string GetKey(HttpContext httpContext)
  {
    HttpRequest request = httpContext.Request;
    IEnumerable<string> query = request.Query
      .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
      .SelectMany(p => p.Value.Select(v => $"{Uri.EscapeDataString(p.Key.ToLowerInvariant())}={Uri.EscapeDataString(v ?? string.Empty)}"));

    IEnumerable<string> permissions = httpContext.User.FindAll(PlatformusClaimTypes.Permission).Select(c => c.Value).Distinct().Order(StringComparer.Ordinal);
    string user = httpContext.User.Identity?.IsAuthenticated == true ? $"user:{string.Join(",", permissions)}" : "anonymous";

    return $"{request.Path.Value?.ToLowerInvariant()}?{string.Join("&", query)}|{CultureInfo.CurrentCulture.Name}|{user}";
  }

  private static string GetETag(byte[] content)
  {
    return $"\"{Convert.ToHexStringLower(SHA256.HashData(content))[..32]}\"";
  }

  // A path is in the list with the nested ones (e.g. "/api/v1/menus/3" is in "/api/v1/menus", "/api/v1/menu-items" isn't).
  private static bool IsInPaths(PathString path, IEnumerable<string> paths)
  {
    return paths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
  }
}
