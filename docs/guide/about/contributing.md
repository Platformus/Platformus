# Contributing

Platformus is developed on [GitHub](https://github.com/Platformus/Platformus). Bug reports, questions, ideas, and pull
requests are welcome.

## Reporting a problem

Open an [issue](https://github.com/Platformus/Platformus/issues) with:

- the version of Platformus, .NET, and the database provider;
- what you did, what you expected, and what happened (the request and the response of the API, or a screenshot of the
  admin panel);
- the exception from the log, for an error;
- the smallest code that reproduces it, if it’s about your own module.

Check [Common problems](../troubleshooting/common-problems.md) first: many of them are the setup.

## The repository

| Path | Contents |
|---|---|
| `src/` | The packages of Platformus |
| `templates/` | The template (`dotnet new platformus`) |
| `samples/` | The samples |
| `tests/` | The unit tests, the integration tests, and the host they start |
| `docs/` | This documentation |
| `ARCHITECTURE.md` | How Platformus is built |
| `CONVENTIONS.md` | The code style and organization |

## Building and testing

You need the .NET 11 SDK.

```console
dotnet build Platformus.slnx
dotnet test Platformus.slnx
```

The integration tests run the API on SQLite, each test class with its own database and file storage in the temporary
folder. The tests of S3 and Azure Blob Storage run when the storages are set by the environment variables (e.g. MinIO
and Azurite), see `tests/README.md`.

## The conventions

The code follows `CONVENTIONS.md`. The main points:

- the formatting rules are in `.editorconfig`, and the build checks the code style;
- the files are UTF-8 with BOM, CRLF, two spaces for indentation;
- each `.cs` file starts with the SPDX license header, and the repository follows the [REUSE](https://reuse.software/)
  specification;
- the public types and members have XML documentation (the API reference is built from it).

## Pull requests

- Discuss a large change in an issue first, so the design is agreed before the code is written.
- Add or update the tests.
- Update the documentation (`docs/`) if the behavior changes.
- Keep a pull request to one change.

## The documentation

The documentation is built by [DocFX](https://dotnet.github.io/docfx/):

```console
dotnet tool update -g docfx
cd docs
docfx docfx.json --serve
```

The articles are in `docs/guide`, and the screenshots in `docs/images/screenshots`. See `docs/README.md` for the
details.

## See also

- [License](license.md)
