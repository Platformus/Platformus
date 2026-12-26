# Settings reference

The settings of Platformus are in the sections of the configuration (`appsettings.json`, the environment variables, or
the [configurations](configurations.md) of the admin panel, except for the
[protected sections](configurations.md#the-protected-sections)).

## The server

| Section | Settings | Page |
|---|---|---|
| `ConnectionStrings` | `Default` (the template) | [Database](database.md) |
| `Installation:Administrator` | `Email`, `Password` | [Installation](../getting-started/installation.md) |
| `AccessTokenGenerator` | `ServerKey`, `Issuer`, `Audience`, `Expires` (15), `ClockSkew` (30 s) | [Login and accounts](../access/login-and-accounts.md) |
| `RefreshTokens` | `Expires` (30 days, in minutes), `ReuseInterval` (30 s) | [Login and accounts](../access/login-and-accounts.md) |
| `Account` | `Url`, `PasswordResetExpires` (60), `EmailChangeExpires` (60) | [Login and accounts](../access/login-and-accounts.md#a-forgotten-password) |
| `Smtp` | `Host`, `Port` (587), `UseSsl` (true), `Username`, `Password`, `SenderEmail`, `SenderName` | [Login and accounts](../access/login-and-accounts.md#emails) |
| `FileStorage` | `BaseUrl`, `RootPath`, `Origin`, `Identifier`, `Secret`, `MaxFileSize` (100 MB), `FileExtensions` (any), `TemporaryFileLifetime` (1 day), `TokenLifetime` (1 hour) | [Storage](../files/storage.md) |
| `Images` | `Sizes`, `MaxSize` (4000), `MaxPixels` (25 000 000), `Quality` (80) | [Delivery and images](../files/delivery-and-images.md) |
| `HtmlValues` | `IframeHosts` | [Member types](../content/member-types.md#text-and-html) |
| `Website` | `TemplatePath`, `Templates`, `ExcludedClasses`, `UseCultureSegment`, `TimeZone`, `ImageWidths`, `RssFeeds`, `CacheExpiration`, `FormSubmissionsPath` | [Pages and views](../website/pages-and-views.md#options) |
| `Forms` | `CloudflareTurnstileSiteKey`, `CloudflareTurnstileSecretKey`, `GoogleReCaptchaSiteKey`, `GoogleReCaptchaSecretKey`, `CaptchaHostnames`, `FileExtensions`, `MaxFileSize` | [Forms](../content/forms.md) |
| `Webhooks` | `RetryDelays` (10, 60, 600 s) | [Webhooks](../events/webhooks.md#delivery) |
| `Admin` | `Path` (`/admin`) | [Deployment](deployment.md#the-admin-panel) |

`ContentCacheOptions` (the cache of the API: `IsEnabled`, `CachedPaths`, `Expiration`, `SizeLimit`,
`MaxResponseSize`) is set in the code by `services.Configure`, see
[Caching responses](../http-api/caching.md#options). The maximum `limit` of the lists of the API (1000) is set in the
same way by `MagicalizerOptions.MaxLimit`, see [Getting objects](../http-api/getting-objects.md#a-list).

The settings without a valid value stop the application at the start with a message, see
[Common problems](../troubleshooting/common-problems.md#the-application-doesnt-start).

## The admin panel

The admin panel reads `wwwroot/appsettings.json` of its project, as it runs in the browser:

| Section | Settings | Page |
|---|---|---|
| `Brand` | `Name`, `LogoUrl` | [Menu, widgets, and brand](../admin/menu-widgets-and-brand.md#the-brand) |
| `Files` | `MaxFileSize` (the same as `FileStorage:MaxFileSize`) | [Storage](../files/storage.md#upload-limits) |
| `Website` | `BaseUrl`, `UseCultureSegment` (the links of the previews) | [Publication and preview](../content/publication.md#preview) |

> [!NOTE]
> The settings of the admin panel are public, as the browser downloads them: never put the secrets there.

## See also

- [Configurations](configurations.md), the settings edited in the admin panel
- [Deployment](deployment.md)
