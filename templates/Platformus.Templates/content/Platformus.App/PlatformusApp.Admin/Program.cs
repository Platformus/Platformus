using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Platformus.Content.Admin;
using Platformus.Core.Admin;
using Platformus.Core.Admin.Extensions;
using Platformus.Installation.Admin;

// The admin panel of the website with the standard sections of Platformus (the content, the files, the access, and the
// configuration). The pages, the menu items, and the home page widgets of the app are added by a module of its own (a
// class derived from PlatformusAdminModule, added here). The rich text editor (TinyMCE) is loaded from the CDN.
WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddPlatformusAdmin(p => p
  .AddModule<InstallationAdminModule>()
  .AddModule<ContentAdminModule>()
);

builder.Services.Configure<TinyMCEOptions>(o => o.ScriptSrc = "https://cdn.jsdelivr.net/npm/tinymce@8.10.2/tinymce.min.js");
await builder.Build().RunAsync();
