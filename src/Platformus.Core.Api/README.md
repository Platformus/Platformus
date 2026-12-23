# Platformus.Core.Api

The REST API of the Platformus core, built with [Magicalizer](https://magicalizer.net/): the files, the users and the
authentication, the roles and permissions, the cultures, and the configurations. It adds Platformus to an ASP.NET Core
app, with the modules it uses.

```csharp
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
);

WebApplication app = builder.Build();

app.UseRouting();
app.UsePlatformusCoreApi();
app.Run();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
