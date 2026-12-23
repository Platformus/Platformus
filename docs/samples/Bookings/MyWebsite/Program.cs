using Microsoft.EntityFrameworkCore;
using MyWebsite;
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

builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);

#region Modules
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
  .AddModule<BookingsModule>()
);
#endregion

builder.Services.AddPlatformusFiles();

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();
await app.InstallPlatformusAsync();

app.UsePlatformusAdmin();
app.UseStaticFiles();
app.UsePlatformusWebsite();
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();

public partial class Program;
