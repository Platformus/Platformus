// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Platformus.Website.Rss;

// Writes an RSS feed (RSS 2.0) with the items of all the providers, the newest ones first, in the current culture.
internal static class RssHandler
{
  public static async Task WriteAsync(HttpContext httpContext, RssFeed feed)
  {
    IServiceProvider services = httpContext.RequestServices;
    WebsiteOptions options = services.GetRequiredService<IOptions<WebsiteOptions>>().Value;
    List<RssItem> items = [];

    foreach (IRssItemProvider provider in services.GetServices<IRssItemProvider>())
      items.AddRange(await provider.GetItemsAsync(feed, httpContext.RequestAborted));

    httpContext.Response.ContentType = "application/rss+xml; charset=utf-8";

    await using XmlWriter writer = XmlWriter.Create(httpContext.Response.Body, new XmlWriterSettings { Async = true, Encoding = new UTF8Encoding(false) });

    await writer.WriteStartDocumentAsync();
    await writer.WriteStartElementAsync(null, "rss", null);
    await writer.WriteAttributeStringAsync(null, "version", null, "2.0");
    await writer.WriteStartElementAsync(null, "channel", null);
    await writer.WriteElementStringAsync(null, "title", null, feed.Title);
    await writer.WriteElementStringAsync(null, "link", null, WebsiteUrls.ToAbsolute(httpContext, WebsiteUrls.AddCurrentCulture("/", options)));
    await writer.WriteElementStringAsync(null, "description", null, feed.Description ?? feed.Title);

    foreach (RssItem item in items.OrderByDescending(i => i.Published).Take(feed.MaxItems))
    {
      string url = WebsiteUrls.ToAbsolute(httpContext, WebsiteUrls.AddCurrentCulture(item.Url, options));

      await writer.WriteStartElementAsync(null, "item", null);
      await writer.WriteElementStringAsync(null, "title", null, item.Title);
      await writer.WriteElementStringAsync(null, "link", null, url);
      await writer.WriteElementStringAsync(null, "guid", null, url);
      await writer.WriteElementStringAsync(null, "pubDate", null, DateTime.SpecifyKind(item.Published, DateTimeKind.Utc).ToString("r", CultureInfo.InvariantCulture));

      if (!string.IsNullOrEmpty(item.Description))
        await writer.WriteElementStringAsync(null, "description", null, item.Description);

      await writer.WriteEndElementAsync();
    }

    await writer.WriteEndElementAsync();
    await writer.WriteEndElementAsync();
    await writer.WriteEndDocumentAsync();
  }
}
