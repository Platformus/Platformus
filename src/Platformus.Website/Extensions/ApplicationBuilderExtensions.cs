// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Website.Localization;

namespace Platformus.Website.Extensions;

/// <summary>
/// Registration of the site middleware.
/// </summary>
public static class ApplicationBuilderExtensions
{
  /// <summary>
  /// Redirects (301) the URLs of the site to their only form, so a page doesn't have duplicates: without the trailing
  /// slash ("/en/about/" becomes "/en/about") and with the culture in lowercase ("/EN/about" becomes "/en/about", if
  /// the URLs start with the cultures). The query string is kept. It's called before the routing, after the admin panel
  /// and the static files.
  /// </summary>
  /// <param name="app">Application builder.</param>
  public static void UsePlatformusWebsite(this IApplicationBuilder app)
  {
    bool useCultureSegment = app.ApplicationServices.GetRequiredService<IOptions<WebsiteOptions>>().Value.UseCultureSegment;

    app.Use(async (context, next) => {
      string path = context.Request.Path.Value ?? "/";
      string url = path.TrimEnd('/');

      if (url.Length == 0)
        url = "/";

      if (useCultureSegment)
      {
        RequestLocalizationOptions localizationOptions = context.RequestServices.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;
        string? cultureId = CultureRouteConstraint.GetCultureId(localizationOptions, url);

        if (cultureId != null)
          url = "/" + cultureId.ToLowerInvariant() + url[(1 + cultureId.Length)..];
      }

      // Only the pages are redirected, a form isn't sent again with another method.
      if (url != path && (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)))
      {
        context.Response.Redirect(context.Request.PathBase + url + context.Request.QueryString, permanent: true);
        return;
      }

      await next();
    });
  }
}
