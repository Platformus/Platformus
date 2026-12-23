// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Platformus.Content.Api;
using Platformus.Content.Api.OpenApi.Extensions;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Api.OpenApi.Extensions;
using Platformus.Core.Data.Extensions;
using Platformus.Files.Extensions;
using Platformus.Installation.Api;
using Platformus.Installation.Api.Extensions;
using Platformus.TestHost;
using Platformus.Website;
using Platformus.Website.Extensions;

// The host of the integration tests: the same setup as an app (see MyApp), but on SQLite and with the test entity
// (Product). The tests set the connection string and the other options (see PlatformusFactory).
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("Default")
  ?? throw new InvalidOperationException("The connection string 'Default' isn't set.");

// SQLite needs a few fixes to behave like the other databases (see the interceptor).
builder.Services.AddDbContext<DbContext, TestDbContext>(options => options.UseSqlite(connectionString).AddInterceptors(new SqliteCompatibilityInterceptor()));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);
builder.Services.AddPlatformusFiles();
builder.Services.AddScoped<Platformus.Website.Sitemaps.ISitemapNodeProvider, SearchSitemapNodeProvider>();
builder.Services.AddAuthorization(options => {
  options.AddCrudPolicies<Platformus.TestHost.Products.ProductDto>(Platformus.Content.Shared.Permissions.ContentView, Platformus.Content.Shared.Permissions.ContentManage);
});

builder.Services.AddOpenApi(options => options.AddPlatformusCoreApi().AddPlatformusContentApi());

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();
await app.InstallPlatformusAsync();
app.MapOpenApi();

app.UsePlatformusWebsite();

// The cultures of the requests are the ones in the database (English is the default one), so the tests don't depend on
// the culture of the machine.
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();

/// <summary>
/// Entry point of the test host (public, so the tests can start it by <c>WebApplicationFactory&lt;Program&gt;</c>).
/// </summary>
public partial class Program
{
}
