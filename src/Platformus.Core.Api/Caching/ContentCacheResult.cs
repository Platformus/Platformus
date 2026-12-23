// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Platformus.Core.Api.Caching;

/// <summary>
/// Writes a cached response of the content API, or 304 Not Modified if the client has it (by the ETag).
/// </summary>
public class ContentCacheResult : IActionResult
{
  private readonly ContentCacheEntry entry;

  /// <summary>
  /// Creates the result.
  /// </summary>
  public ContentCacheResult(ContentCacheEntry entry)
  {
    this.entry = entry;
  }

  /// <inheritdoc/>
  public async Task ExecuteResultAsync(ActionContext context)
  {
    HttpResponse response = context.HttpContext.Response;

    response.StatusCode = StatusCodes.Status200OK;

    foreach (KeyValuePair<string, string> header in this.entry.Headers)
      response.Headers[header.Key] = header.Value;

    if (WriteHeaders(context.HttpContext, this.entry)) return;

    response.ContentType = this.entry.ContentType;
    response.ContentLength = this.entry.Body.Length;
    await response.Body.WriteAsync(this.entry.Body, context.HttpContext.RequestAborted);
  }

  /// <summary>
  /// Sets the caching headers of the response, and 304 Not Modified if the client has the same response already.
  /// </summary>
  /// <param name="httpContext">Context of the request.</param>
  /// <param name="entry">Response.</param>
  /// <returns><c>true</c> if it's 304 Not Modified (then the response has no body).</returns>
  public static bool WriteHeaders(HttpContext httpContext, ContentCacheEntry entry)
  {
    HttpResponse response = httpContext.Response;

    response.Headers.ETag = entry.ETag;

    // The client can keep the response, but it must check that it's still the same one (with the ETag) every time.
    // The response depends on the user and the culture, so the shared caches keep it for these ones only. The response
    // of an authenticated user (e.g. with the drafts) isn't kept by the shared caches (e.g. a CDN) at all, as the user
    // can be authenticated by a cookie, which isn't in the Vary header.
    if (string.IsNullOrEmpty(response.Headers.CacheControl))
      response.Headers.CacheControl = httpContext.User.Identity?.IsAuthenticated == true ? "private, no-cache" : "no-cache";

    response.Headers.Append(HeaderNames.Vary, "Authorization, Accept-Language");

    if (!IsNotModified(httpContext.Request, entry.ETag))
      return false;

    response.StatusCode = StatusCodes.Status304NotModified;
    response.ContentLength = null;
    return true;
  }

  private static bool IsNotModified(HttpRequest request, string eTag)
  {
    return request.Headers.IfNoneMatch.Any(values => values != null && values.Split(',').Select(v => v.Trim()).Any(v => v == "*" || v == eTag || v == $"W/{eTag}"));
  }
}
