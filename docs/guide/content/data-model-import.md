# Moving the data model

The data model (the classes, their members, and their API methods) is made in the admin panel, so it lives in the
database. The export and the import move it between the servers: from the development to the production one, from a
sample to your project, or from one project to another.

## Export

On **Configuration → Classes**, **Export all** saves the whole data model to a JSON file. Select some classes to export
only them: the file has the classes their relations refer to too, so it can be imported on its own.

![Exporting the classes](../../images/screenshots/admin-data-model-export.png)

The file has the data model only, not the objects.

## Import

**Import** on the same page opens the import of a file. The file is checked first, and the page shows what will be
done, class by class and member by member:

| Action | What it means |
|---|---|
| Create | The class or the member isn’t here, it will be created |
| Exists | It’s here, the same, it’s skipped |
| Exists, differs | It’s here but differs (e.g. another type), it’s skipped |

![The plan of the import](../../images/screenshots/admin-data-model-import.png)

The classes and the members are matched by their codes. The existing ones are never changed or deleted, so an import
only adds what’s missing and can’t break the content. If there is an error (e.g. a relation to a class that isn’t here
or in the file), nothing is imported.

## By the API

The same is done by the API, e.g. in a deployment script, by a user with the **Manage data model** permission (e.g. an
[API key](../access/api-keys.md)):

```http
GET  /api/v1/data-model/export
GET  /api/v1/data-model/export?classids=3,7
POST /api/v1/data-model/import/plan
POST /api/v1/data-model/import
```

`import/plan` checks the file without importing it, and returns the same plan as the admin panel. The file is the body
of the request.

The response of `import` is `200 OK` with the plan of what is done, or `400 Bad Request` with the plan that has the
errors:

```json
{ "errors": ["The file isn't a data model of Platformus."], "classes": [], "isValid": false, "hasChanges": false }
```

> [!TIP]
> Keep the exported data model in the repository of the project: it’s the schema of the content, and a new environment
> gets it by one import.

## See also

- [Importing content](../recipes/importing-content.md), the objects after the classes
- [Classes](classes.md)
