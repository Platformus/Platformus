// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Website.Caching;
using Platformus.Website.Rss;
using Platformus.Website.Sitemaps;

namespace Platformus.Website.Extensions;

/// <summary>
/// Registration of the site endpoints.
/// </summary>
public static class EndpointRouteBuilderExtensions
{
  /// <summary>
  /// Maps the site:
  /// <list type="bullet">
  ///   <item>
  ///   the pages as the fallback: the URLs that no other endpoint (e.g. the API or a page of the app) handles and that
  ///   aren't files (e.g. "/styles.css") are the URLs of the objects. They are handled by the
  ///   <see cref="WebsiteController.IndexAsync"/> action of the package, which renders the templates of the classes
  ///   (see <see cref="WebsiteOptions"/>);
  ///   </item>
  ///   <item>
  ///   the submissions of the forms at <see cref="WebsiteOptions.FormSubmissionsPath"/>, handled by the
  ///   <see cref="WebsiteController.SubmitFormAsync"/> action;
  ///   </item>
  ///   <item>the sitemap ("/sitemap.xml", see <see cref="ISitemapNodeProvider"/>);</item>
  ///   <item>the RSS feeds (see <see cref="WebsiteOptions.RssFeeds"/> and <see cref="IRssItemProvider"/>).</item>
  /// </list>
  /// The pages, the sitemap, and the feeds are cached if the app uses the output caching (<c>app.UseOutputCache()</c>,
  /// after the request localization), see <see cref="WebsiteOutputCachePolicy"/>.
  /// </summary>
  /// <param name="endpoints">Endpoint route builder.</param>
  /// <returns>Endpoint convention builder of the pages.</returns>
  public static IEndpointConventionBuilder MapPlatformusWebsite(this IEndpointRouteBuilder endpoints)
  {
    WebsiteOptions options = endpoints.ServiceProvider.GetRequiredService<IOptions<WebsiteOptions>>().Value;

    endpoints.MapControllerRoute("PlatformusWebsiteFormSubmissions", options.FormSubmissionsPath.Trim('/'), new { controller = WebsiteController.Name, action = "SubmitForm" });
    endpoints.MapGet("/sitemap.xml", SitemapHandler.WriteAsync).CacheOutput(WebsiteOutputCachePolicy.Name).ExcludeFromDescription();

    foreach (RssFeed feed in options.RssFeeds)
      endpoints.MapGet(feed.Path, (HttpContext httpContext) => RssHandler.WriteAsync(httpContext, feed)).CacheOutput(WebsiteOutputCachePolicy.Name).ExcludeFromDescription();

    // The pages are cached by the attribute of the action, as the fallback endpoint is replaced by the one of the action.
    return endpoints.MapFallbackToController("Index", WebsiteController.Name).WithDisplayName("Platformus website page");
  }
}
