# Tests

The tests of Platformus: the unit tests of the code without the database and the integration tests of the API on
a real database. Each test class covers one area, and the test names say what is checked.

| Project | What it tests |
|---|---|
| `Platformus.UnitTests` | The password hashes, the tokens, the paths of the storage, the validators, and the member types. |
| `Platformus.IntegrationTests` | The API through HTTP: the installation, the authentication and the authorization, the content, the files and the file storages (the file system, S3, and Azure Blob Storage), the cache, the events, the menus, the forms, the data model, and the code-first entities. |
| `Platformus.TestHost` | The host the integration tests start: the setup of an app on SQLite with a test entity (`Product`). |

## Running

```
dotnet test Platformus.slnx
```

One project or one class:

```
dotnet test --project tests/Platformus.UnitTests
dotnet test --project tests/Platformus.IntegrationTests --filter-class "*ObjectTests"
```

The tests are run by Microsoft Testing Platform, it's turned on in `global.json` in the root folder.

Each test class of the integration tests starts its own host with its own SQLite database and file storage in the
temporary folder, so the classes run in parallel and leave nothing behind.

The tests of S3 and Azure Blob Storage are skipped unless the storages are set by the environment variables: the
prefix followed by the name of a `FileStorage` option. The bucket or container is created if it doesn't exist, each
test works in its own folder and deletes it. E.g. with MinIO and Azurite:

```
PLATFORMUS_TESTS_S3_Origin=http://localhost:9000
PLATFORMUS_TESTS_S3_RootPath=platformus-tests
PLATFORMUS_TESTS_S3_Identifier=minioadmin
PLATFORMUS_TESTS_S3_Secret=minioadmin

PLATFORMUS_TESTS_AZUREBLOB_Origin=http://127.0.0.1:10000/devstoreaccount1
PLATFORMUS_TESTS_AZUREBLOB_RootPath=platformus-tests
PLATFORMUS_TESTS_AZUREBLOB_Identifier=devstoreaccount1
PLATFORMUS_TESTS_AZUREBLOB_Secret=<the well-known key of Azurite>
```

## Coverage

```
dotnet test Platformus.slnx --coverlet --coverlet-output-format cobertura
```

Each test project writes its `coverage.cobertura.*.xml` to the `TestResults` folder in the root one (any report tool can
merge them, e.g. ReportGenerator).
