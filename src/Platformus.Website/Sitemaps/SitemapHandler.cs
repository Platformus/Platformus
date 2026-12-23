// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using System.Xml;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Models;
using Platformus.Core.Filters;

namespace Platformus.Website.Sitemaps;

// Writes the sitemap ("/sitemap.xml") with the pages of all the providers. If the URLs start with the cultures, each
// page is there for each culture.
internal static class SitemapHandler
{
  private const string Namespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

  public static async Task WriteAsync(HttpContext httpContext)
  {
    IServiceProvider services = httpContext.RequestServices;
    WebsiteOptions options = services.GetRequiredService<IOptions<WebsiteOptions>>().Value;
    List<SitemapNode> nodes = [];

    foreach (ISitemapNodeProvider provider in services.GetServices<ISitemapNodeProvider>())
      nodes.AddRange(await provider.GetNodesAsync(httpContext.RequestAborted));

    List<string?> cultureIds = options.UseCultureSegment
      ? (await services.GetRequiredService<IService<string, Culture, CultureFilter>>().GetAllAsync(sortings: [new Sorting<Culture>(true, c => c.Id)], cancellationToken: httpContext.RequestAborted)).Select(c => (string?)c.Id).ToList()
      : [null];

    httpContext.Response.ContentType = "application/xml; charset=utf-8";

    await using XmlWriter writer = XmlWriter.Create(httpContext.Response.Body, new XmlWriterSettings { Async = true, Encoding = new UTF8Encoding(false) });

    await writer.WriteStartDocumentAsync();
    await writer.WriteStartElementAsync(null, "urlset", Namespace);

    foreach (SitemapNode node in nodes)
    {
      foreach (string? cultureId in cultureIds)
      {
        await writer.WriteStartElementAsync(null, "url", Namespace);
        await writer.WriteElementStringAsync(null, "loc", Namespace, WebsiteUrls.ToAbsolute(httpContext, cultureId == null ? node.Url : WebsiteUrls.AddCulture(node.Url, cultureId)));

        if (node.LastModified != null)
          await writer.WriteElementStringAsync(null, "lastmod", Namespace, node.LastModified.Value.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));

        await writer.WriteEndElementAsync();
      }
    }

    await writer.WriteEndElementAsync();
    await writer.WriteEndDocumentAsync();
  }
}
