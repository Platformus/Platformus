# Platformus.Installation.Api

Installs a Platformus app: creates the first administrator from the configuration. It does nothing if the app is
installed already, so it's safe on every start.

```csharp
builder.Services.AddPlatformus(p => p.AddModule<InstallationModule>());

WebApplication app = builder.Build();

await app.InstallPlatformusAsync();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
