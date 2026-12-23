// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;

namespace Platformus.Core.Admin.Hosting.Extensions;

/// <summary>
/// Serving of the admin panel (the Blazor WebAssembly app referenced by the app) by the app. The API doesn't know about
/// the admin panel, so the admin panel may be served by the app or hosted separately (e.g. as static files).
/// </summary>
public static class AdminWebApplicationExtensions
{
  // Forbids showing the admin panel in a frame of another site (e.g. a hidden frame under a button of a malicious site
  // makes the logged in user click "Delete").
  private const string ContentSecurityPolicy = "frame-ancestors 'none'";

  /// <summary>
  /// Serves the admin panel at <see cref="AdminOptions.Path"/> ("/admin" by default): its files, and its page for all
  /// the other addresses there. The base address of the page ("&lt;base href="/" /&gt;" in its "index.html") is set to
  /// the path, so the admin panel combines its paths with it (e.g. "/forms" becomes "/admin/forms"). It's called before
  /// <c>app.UseStaticFiles()</c>.
  /// A site at the root (e.g. <c>app.MapPlatformusWebsite()</c>) needs the admin panel in a folder, as both of them
  /// handle all the addresses.
  /// Its responses forbid showing it in a frame of another site (by the content security policy).
  /// </summary>
  /// <param name="app">Web application.</param>
  public static void UsePlatformusAdmin(this WebApplication app)
  {
    AdminOptions options = app.Configuration.GetSection(AdminOptions.SectionName).Get<AdminOptions>() ?? new AdminOptions();
    string path = options.Path.TrimEnd('/');

    if (path.Length == 0)
    {
      app.Use(SetContentSecurityPolicyAsync);
      app.UseBlazorFrameworkFiles();
      app.MapFallback(WriteIndexAsync);
      return;
    }

    app.Map(path, admin => {
      admin.Use(SetContentSecurityPolicyAsync);
      admin.UseBlazorFrameworkFiles();
      admin.UseStaticFiles();
      admin.UseRouting();
      admin.UseEndpoints(endpoints => endpoints.MapFallback(WriteIndexAsync));
    });
  }

  // Adds the content security policy (see ContentSecurityPolicy) to the responses of the admin panel.
  private static Task SetContentSecurityPolicyAsync(HttpContext context, RequestDelegate next)
  {
    context.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
    return next(context);
  }

  // Writes the page of the admin panel with the base address set to its path (e.g. "/admin/"). The path itself is
  // redirected to the one with the slash (e.g. "/admin" to "/admin/"), as the pages must be under the base address.
  private static async Task WriteIndexAsync(HttpContext context)
  {
    if (!context.Request.Path.HasValue)
    {
      context.Response.Redirect($"{context.Request.PathBase}/{context.Request.QueryString}");
      return;
    }

    IFileInfo file = context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider.GetFileInfo("index.html");

    if (!file.Exists)
    {
      context.Response.StatusCode = StatusCodes.Status404NotFound;
      return;
    }

    string html;

    using (StreamReader reader = new StreamReader(file.CreateReadStream()))
      html = await reader.ReadToEndAsync(context.RequestAborted);

    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers.CacheControl = "no-cache";
    await context.Response.WriteAsync(html.Replace("<base href=\"/\" />", $"<base href=\"{context.Request.PathBase}/\" />", StringComparison.Ordinal), context.RequestAborted);
  }
}
