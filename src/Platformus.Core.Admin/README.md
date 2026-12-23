# Platformus.Core.Admin

The Blazor WebAssembly admin panel of Platformus with the files, access, and configuration sections, and its components
for the pages of the apps: tables, filters, fields, file pickers, and dialogs. A page of the admin panel is made of
them, with a minimum of its own HTML, CSS, and JavaScript.

It's referenced by the admin panel project of the app (and of its own modules).

```csharp
builder.Services.AddPlatformusAdmin(p => p
  .AddModule<InstallationAdminModule>()
  .AddModule<ContentAdminModule>()
);
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
