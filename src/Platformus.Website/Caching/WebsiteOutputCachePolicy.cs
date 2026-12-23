// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Services;

namespace Platformus.Website.Caching;

/// <summary>
/// Output cache policy of the pages, the sitemap, and the feeds of the site: the anonymous GET responses are cached by
/// the URL (with the query string, e.g. "/blog?page=2" is a page of a list) and the current culture (it can be chosen
/// by the browser language) for <see cref="WebsiteOptions.CacheExpiration"/>, and evicted on every change of the
/// content (see <see cref="WebsiteCacheEventHandler"/>).
/// The responses that depend on the visitor aren't cached: the ones with the cookies (e.g. the result of a form
/// submission is read from the temporary data, it removes their cookie), and the ones to the visitors who have the
/// temporary data (e.g. who return after a form submission) are rendered anew. The previews of the objects that aren't
/// published (see <see cref="PreviewTokenService"/>) aren't cached either, so they aren't shown after the tokens
/// expire.
/// </summary>
public class WebsiteOutputCachePolicy : IOutputCachePolicy
{
  /// <summary>
  /// Name of the policy.
  /// </summary>
  public const string Name = "PlatformusWebsite";

  /// <summary>
  /// Tag of the cached responses, they are evicted by it.
  /// </summary>
  public const string Tag = "platformus-website";

  /// <inheritdoc/>
  public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
  {
    HttpContext httpContext = context.HttpContext;
    HttpRequest request = httpContext.Request;
    string tempDataCookieName = httpContext.RequestServices.GetRequiredService<IOptions<CookieTempDataProviderOptions>>().Value.Cookie.Name!;
    bool isCacheable = (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) &&
      !request.Headers.ContainsKey("Authorization") && httpContext.User.Identity?.IsAuthenticated != true &&
      !request.Cookies.ContainsKey(tempDataCookieName) && !request.Query.ContainsKey(PreviewTokenService.ParameterName);

    context.EnableOutputCaching = true;
    context.AllowCacheLookup = isCacheable;
    context.AllowCacheStorage = isCacheable;
    context.AllowLocking = true;
    context.Tags.Add(Tag);
    context.CacheVaryByRules.QueryKeys = "*";
    context.CacheVaryByRules.VaryByValues["culture"] = CultureInfo.CurrentUICulture.Name;
    context.ResponseExpirationTimeSpan = httpContext.RequestServices.GetRequiredService<IOptions<WebsiteOptions>>().Value.CacheExpiration;
    return ValueTask.CompletedTask;
  }

  /// <inheritdoc/>
  public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation)
  {
    return ValueTask.CompletedTask;
  }

  /// <inheritdoc/>
  public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation)
  {
    HttpResponse response = context.HttpContext.Response;

    if (response.StatusCode != StatusCodes.Status200OK || response.Headers.SetCookie.Count != 0)
      context.AllowCacheStorage = false;

    return ValueTask.CompletedTask;
  }
}
