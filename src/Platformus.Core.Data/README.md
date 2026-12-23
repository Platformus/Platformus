# Platformus.Core.Data

The database of the Platformus core (Entity Framework Core): the mapping of the core entities and the configuration
provider that reads the configurations edited in the admin panel from the database.

It comes with `Platformus.Core.Api`.

```csharp
builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlite(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);

WebApplication app = builder.Build();

await app.EnsurePlatformusDatabaseCreatedAsync();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
