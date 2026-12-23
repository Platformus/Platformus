# OpenAPI

The OpenAPI document describes the content API the way your content model is: each class has its own paths, the schema
of its objects, and the parameters of its filters. So the clients and the types are generated for your classes, not for
the abstract objects.

![The API of the posts in Swagger UI](../../images/screenshots/api-openapi.png)

## Adding the document

Reference `Platformus.Core.Api.OpenApi` and `Platformus.Content.Api.OpenApi`, and add the document of ASP.NET Core:

```csharp
builder.Services.AddOpenApi(options => options.AddPlatformusCoreApi().AddPlatformusContentApi());

// ...

app.MapOpenApi().RequireAuthorization(PlatformusPolicies.Of<Class>(HttpMethod.Get));
```

The document is at `/openapi/v1.json`. It lists all the classes, so here it’s available only to the users who can view
the data model. In the development, `MapOpenApi()` alone is handier.

The document is built from the current classes: a class or a member added in the admin panel is there by the next
request.

## A viewer

The document can be shown by any viewer, e.g. Swagger UI:

```console
dotnet add package Swashbuckle.AspNetCore.SwaggerUI
```

```csharp
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "My API"));
```

If the viewer or the generator doesn’t support OpenAPI 3.2 (“The provided definition does not specify a valid version
field”), set an older version of the document:

```csharp
builder.Services.AddOpenApi(options => {
  options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
  options.AddPlatformusCoreApi().AddPlatformusContentApi();
});
```

## Generating a client

E.g. the types for TypeScript:

```console
npx openapi-typescript https://localhost:5001/openapi/v1.json -o src/api.d.ts
```

The schema of a class is named by its slug, e.g. `Objects.Posts` for the objects, `Objects.Posts.Create` for the body of
`POST`, and `Objects.Posts.Replace` for the one of `PUT`:

```ts
import type { components } from './api';

type Post = components['schemas']['Objects.Posts'];
```

## See also

- [Endpoints](overview.md)
- [Classes](../content/classes.md)
- [OpenAPI in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/overview)
