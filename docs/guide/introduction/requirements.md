# Requirements

## .NET

Platformus targets .NET 11, so the application needs the .NET 11 SDK to build and the ASP.NET Core 11 runtime to run.
The admin panel is a Blazor WebAssembly app, built by the same SDK.

## Database

Platformus keeps its tables in the database of the application, through Entity Framework Core, so any relational
provider of EF Core 11 works. The template and the samples use SQLite, so they run without any setup; PostgreSQL
(`Npgsql.EntityFrameworkCore.PostgreSQL`) and SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`) are set by
replacing `UseSqlite` and the package of the provider. The database is created by `EnsureCreated` or by your migrations.

## File storage

The files are kept on the disk of the server by default. Amazon S3 (or a compatible service) and Azure Blob Storage are
added by their packages, `Platformus.FileStorage.S3` and `Platformus.FileStorage.AzureBlob`.

## Browsers

The admin panel runs in the current versions of Chrome, Edge, Firefox, and Safari (on the desktop and on the mobile
devices), as it needs WebAssembly. The website and your frontend have no requirements of Platformus: they are yours.

## Optional services

- **SMTP** for the account emails (e.g. a password reset) and the form handler that sends the submissions by email.
- **A captcha** for the forms of the site: Cloudflare Turnstile or Google reCAPTCHA.

## Next

- [Installation](../getting-started/installation.md)
