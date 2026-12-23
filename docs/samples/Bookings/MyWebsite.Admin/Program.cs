using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MyWebsite.Admin;
using Platformus.Content.Admin;
using Platformus.Core.Admin;
using Platformus.Core.Admin.Extensions;
using Platformus.Installation.Admin;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

#region Modules
builder.Services.AddPlatformusAdmin(p => p
  .AddModule<InstallationAdminModule>()
  .AddModule<ContentAdminModule>()
  .AddModule<BookingsAdminModule>()
);
#endregion

builder.Services.Configure<TinyMCEOptions>(o => o.ScriptSrc = "https://cdn.jsdelivr.net/npm/tinymce@8.10.2/tinymce.min.js");
await builder.Build().RunAsync();
