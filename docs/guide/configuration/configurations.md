# Configurations

A configuration is a group of settings edited in the admin panel (**Configuration → Configurations**), e.g. the SMTP
server, the keys of the captcha, the phone of the shop. The application reads them as an ordinary `IConfiguration`, so
the settings that change after the deployment don’t need a redeploy.

![A configuration with its variables](../../images/screenshots/admin-configurations.png)

## How they work

A configuration has a code (e.g. `Smtp`) and variables with their codes and values (e.g. `Host`). The code of the
configuration is the section, and the code of the variable is the key:

| In the admin panel | In `IConfiguration` |
|---|---|
| Configuration `Smtp`, variable `Host` | `Smtp:Host` |
| Configuration `Shop`, variable `Phone` | `Shop:Phone` |

```csharp
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlite(connectionString), optional: true);
```

So any settings work this way: the ones of Platformus (`Smtp`, `Forms`, `Website`, `Images`), and your own:

```csharp
public class ShopOptions
{
  public string? Phone { get; set; }
  public decimal FreeDeliveryFrom { get; set; }
}

builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection("Shop"));
```

```csharp
public class CartController(IOptionsSnapshot<ShopOptions> shopOptions) : Controller { ... }
```

## The order

The configurations of the database override the JSON files and the user secrets, but not the environment variables
and the command line, so the server can always override them on deployment:

1. `appsettings.json`, `appsettings.{Environment}.json`, the user secrets
2. **The configurations of the database**
3. The environment variables, the command line

`optional: true` lets the application start when the database doesn’t exist yet (e.g. it’s created on the first
start).

## The protected sections

The sections `AccessTokenGenerator`, `Account`, `ConnectionStrings`, and `FileStorage` can’t be set in the admin panel:
the API rejects such configurations, and the ones that are in the database already are ignored. Set them in
`appsettings.json` or the environment variables. Otherwise, a user who can only manage the configurations could sign the
access tokens of the administrators or save the files to another directory of the server.

> [!IMPORTANT]
> Give the `Configuration.Manage` permission only to the ones you trust as the administrators. The SMTP server is set
> there, and the emails that reset the passwords are sent by it. If it doesn’t need to be changed in the admin panel, set
> `Smtp` in the environment variables, nothing overrides them.

## Changes

A change in the admin panel reloads the configuration at once, so `IOptionsSnapshot` and `IOptionsMonitor` get the new
values with the next request (an `IOptions` singleton keeps the value it was created with). With several servers, each
one reloads the configurations from the database by an interval:

```csharp
builder.Configuration.AddPlatformusDatabase(options => options.UseSqlServer(connectionString), reloadInterval: TimeSpan.FromMinutes(1));
```

> [!WARNING]
> The values are stored in the database as plain text, and they are seen by the users with the `Configuration.View`
> permission. Keep the secrets that don’t change (e.g. the password of the SMTP server) in
> the environment variables or a key vault instead.

## Cultures

**Configuration → Cultures** are the cultures of the content (see [Localization](../content/localization.md)). The
application gets them as the supported cultures of the request localization when it starts and when they change, so a
new culture works without a restart.

![The cultures](../../images/screenshots/admin-cultures.png)

## See also

- [Settings reference](settings.md)
- [Login and accounts](../access/login-and-accounts.md#emails), the SMTP settings
