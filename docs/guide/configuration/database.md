# Database

Platformus keeps its data in the database of the application, by Entity Framework Core: its tables are added to your
database context, next to the tables of your own entities (see [Modules](../extending/modules.md#the-database-context)).

## Providers

Any provider of EF Core works: SQLite (the template), SQL Server, PostgreSQL, MySQL. Replace `UseSqlite` (and its
package) in both places of `Program.cs`:

```csharp
string connectionString = builder.Configuration.GetConnectionString("Default")!;

builder.Services.AddDbContext<DbContext, AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlServer(connectionString), optional: true);
```

The context is registered as `DbContext` too, as Platformus works with it.

> [!NOTE]
> SQLite has no decimal type, and EF Core sorts the decimal text with a collation of the current culture. If your own
> entities have the decimals sorted in SQLite, store them as the real numbers (see `EcommerceDbContext.cs` of the
> Ecommerce sample). The member values of the objects aren’t affected.

## Creating the database

`EnsurePlatformusDatabaseCreatedAsync` creates the database with all the tables and the seed data if it doesn’t exist:

```csharp
await app.EnsurePlatformusDatabaseCreatedAsync();
await app.InstallPlatformusAsync();
```

It’s for the development and the first start: it doesn’t change an existing database. When the tables change (a new
version of Platformus or of your entities), update the database by the migrations.

## Migrations

The migrations of the application include the tables of Platformus, as they are in its context:

```console
dotnet ef migrations add Initial
dotnet ef database update
```

Then the database is created and updated by the migrations instead (replace `EnsurePlatformusDatabaseCreatedAsync`):

```csharp
using (IServiceScope scope = app.Services.CreateScope())
  await scope.ServiceProvider.GetRequiredService<DbContext>().Database.MigrateAsync();

await app.InstallPlatformusAsync();
```

After an update of Platformus, add a migration (e.g. `dotnet ef migrations add Platformus6_1`) and check it: it has the
changes of the tables of Platformus.

## Transactions

The services of Platformus save their changes with the events in one transaction (`InTransactionAsync`), and the
events are published after it’s committed. A service of your own that changes several entities does the same:

```csharp
await dbContext.InTransactionAsync(async () => {
  // The changes of several entities, by the services or by the context.
  await dbContext.SaveChangesAsync();
  await eventPublisher.PublishAsync(ModelEvent.Created(order));
});
```

## Backups

The content is in the database, and the files are in the storage (see [Storage](../files/storage.md)): back up both
together. The resized images (`.cache`) don’t need a backup, as they are made again when they are requested.

## See also

- [Deployment](deployment.md)
- [Modules](../extending/modules.md#the-database-context)
- [Services](../extending/services.md#transactions)
