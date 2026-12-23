using Microsoft.EntityFrameworkCore;
using PlatformusApp;
using Platformus.Content.Api;
using Platformus.Core.Admin.Hosting.Extensions;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Data.Extensions;
using Platformus.Files.Extensions;
using Platformus.Installation.Api;
using Platformus.Installation.Api.Extensions;
using Platformus.Website;
using Platformus.Website.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("Default")!;

// The database is SQLite, so the app runs without any setup. Another one is set here and in the project (e.g.
// "UseNpgsql" of "Npgsql.EntityFrameworkCore.PostgreSQL" or "UseSqlServer" of "Microsoft.EntityFrameworkCore.SqlServer").
builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

builder.Services.AddPlatformusFiles();
builder.Services.AddScoped<ContentSeeder>();

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();

// The installer creates the administrator from the configuration, and the seeder creates the page class and the welcome
// page. Both skip what exists already, so they break nothing on the next starts, but they can be removed after the
// first start.
await app.InstallPlatformusAsync();

using (IServiceScope scope = app.Services.CreateScope())
  await scope.ServiceProvider.GetRequiredService<ContentSeeder>().SeedAsync();

if (!app.Environment.IsDevelopment())
  app.UseHsts();

app.UseHttpsRedirection();

// The admin panel is at "/admin".
app.UsePlatformusAdmin();
app.UseStaticFiles();

// The pages are the objects with the URLs, each one is rendered with the view of its class (e.g. "Views/Page.cshtml").
// If only the API is needed (e.g. for a mobile app), the website lines and the "Views" folder are removed.
app.UsePlatformusWebsite();
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();
