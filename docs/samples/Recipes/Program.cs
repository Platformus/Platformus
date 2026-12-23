using App;
using App.Addresses;
using App.Comments;
using App.Events;
using App.FormHandlers;
using App.Import;
using App.Registration;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Api;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Extensions;
using Platformus.Files.Extensions;
using Platformus.Installation.Api;
using Platformus.Installation.Api.Extensions;
using Platformus.Website;
using Platformus.Website.Extensions;
using AuthenticationSchemes = Platformus.Core.Shared.AuthenticationSchemes;
using ClaimTypes = Platformus.Core.Shared.ClaimTypes;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connectionString = builder.Configuration.GetConnectionString("Default")!;

builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
  .AddModule<WebsiteModule>()
);

builder.Services.AddPlatformusFiles();

#region Policy
builder.Services.AddAuthorization(options =>
  options.AddPolicy(Customers.PolicyName, policy => policy
    .AddAuthenticationSchemes(AuthenticationSchemes.Platformus)
    .RequireAuthenticatedUser()
    .RequireClaim(ClaimTypes.Role, Customers.RoleCode)
  )
);
#endregion

builder.Services.AddScoped<RegistrationService>();

#region OwnData
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<IQueryPrefilter<App.Data.Entities.Address, AddressFilter>, AddressPrefilter>();
#endregion

#region Comments
builder.Services.AddScoped<IFormHandler, CommentFormHandler>();
#endregion

#region FormHandler
builder.Services.AddHttpClient<IFormHandler, HttpFormHandler>();
#endregion

#region Events
builder.Services.AddPlatformusEvents(events => events.AddHandler<PostChangesHandler>());
#endregion

builder.Services.AddScoped<PostImporter>();

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();
await app.InstallPlatformusAsync();

#region Import
// dotnet run -- import posts.json
if (args is ["import", string path])
{
  using IServiceScope scope = app.Services.CreateScope();

  await scope.ServiceProvider.GetRequiredService<PostImporter>().ImportAsync(path);
  return;
}
#endregion

app.UseStaticFiles();
app.UsePlatformusWebsite();
app.UseRequestLocalization();
app.UseRouting();
app.UseOutputCache();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();
app.MapPlatformusWebsite();
app.Run();
