# Testing

The best tests of a Platformus application go through HTTP: they check what the visitors and the apps get, with the
routes, the permissions, the validation, and the events. ASP.NET Core runs the application in memory for that, with
`WebApplicationFactory`, and each test class gets its own database and files.

The tests of the recipes are in
[docs/samples/Recipes.Tests](https://github.com/Platformus/Platformus/tree/HEAD/docs/samples/Recipes.Tests).

## The project

A test project (xUnit v3 here) that references the web application:

[!code-xml[](../../samples/Recipes.Tests/Recipes.Tests.csproj)]

The tests are run by
[Microsoft Testing Platform](https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-dotnet-test), the
test platform xUnit v3 uses. Turn it on for `dotnet test` in the `global.json` file in the root folder of the solution:

```json
{
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```

Without it, `dotnet test` stops with the “Testing with VSTest target is no longer supported” error.

## The factory

[!code-csharp[](../../samples/Recipes.Tests/AppFactory.cs)]

- `UseSetting` overrides `appsettings.json` before the application reads it: the database and the files of a test class
  are in its own temporary folder.
- `Pooling=false` closes the connections, so the folder can be deleted.
- The application creates the database and the administrator at the start, as usual, so the tests log in as this
  administrator.
- `ClearProviders` turns off the log, otherwise it’s mixed with the results of the tests. Remove this line to see what
  happens in the application when a test fails.

## Testing your API

The tests create the users and the data they need, so they don’t depend on each other:

[!code-csharp[](../../samples/Recipes.Tests/AddressTests.cs)]

The permissions are worth checking the most: that an anonymous user gets `401`, a user without the permission `403`, and
that nobody gets the data of the others.

## Testing the content

The classes are created by importing the exported data model, the same file the other environments get. So the tests
also notice when the code expects a member that isn’t there anymore:

[!code-csharp[](../../samples/Recipes.Tests/BlogTests.cs)]

A service is taken from a scope of the factory, as the importer here.

## Running

```console
dotnet test
```

```text
Test run summary: Passed!
  total: 4
  failed: 0
  succeeded: 4
  skipped: 0
  duration: 7s 542ms
```

## Replacing the services

`ConfigureTestServices` replaces what shouldn’t work in the tests, e.g. the emails:

```csharp
builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender, FakeEmailSender>());
```

## Other databases

SQLite is fast and needs no server, but the comparison of the strings, the dates, and the errors of the constraints
differ from the other databases. If the production is PostgreSQL or SQL Server, run the tests on it too, e.g. in CI with
the server in a container.

## See also

- [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests)
- [Users see only their own data](own-data.md)
- [Importing content](importing-content.md)
