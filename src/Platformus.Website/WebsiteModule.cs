// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.WebEncoders;
using Platformus.Core.Domain.Services;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Website.Caching;
using Platformus.Website.Localization;
using Platformus.Website.Rss;
using Platformus.Website.Sitemaps;

namespace Platformus.Website;

/// <summary>
/// Site module: the MVC views with <see cref="WebsiteController"/>, the options (the "Website" configuration section,
/// the application can change them by <c>services.Configure&lt;WebsiteOptions&gt;</c>), the providers of the sitemap
/// and the feeds, and the output caching of the pages (it works if the app uses it, <c>app.UseOutputCache()</c>). It
/// needs the content module. The views don't encode the non-Latin characters (e.g. the Cyrillic ones), so the HTML
/// stays readable and small.
/// </summary>
public class WebsiteModule : PlatformusModule
{
  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddControllersWithViews().AddApplicationPart(typeof(WebsiteController).Assembly);
    services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
    services.AddOptions<WebsiteOptions>().BindConfiguration(WebsiteOptions.SectionName);
    services.TryAddEnumerable(ServiceDescriptor.Scoped<ISitemapNodeProvider, ObjectSitemapNodeProvider>());
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IRssItemProvider, ObjectRssItemProvider>());
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventHandler, WebsiteCacheEventHandler>());
    services.AddOutputCache(options => options.AddPolicy(WebsiteOutputCachePolicy.Name, new WebsiteOutputCachePolicy()));

    // The URLs that start with the cultures (e.g. "/uk/blog") set the culture of the request, the other ones (e.g. the
    // root) get the culture of the browser or the default one. The routes of the site controllers can have the culture
    // segment (see CultureRouteConstraint).
    services.Configure<RouteOptions>(options => options.ConstraintMap[CultureRouteConstraint.Name] = typeof(CultureRouteConstraint));
    services.AddOptions<RequestLocalizationOptions>().Configure<IOptions<WebsiteOptions>>((localizationOptions, websiteOptions) => {
      if (websiteOptions.Value.UseCultureSegment)
        localizationOptions.RequestCultureProviders.Insert(0, new UrlSegmentRequestCultureProvider { Options = localizationOptions });
    });
  }
}
