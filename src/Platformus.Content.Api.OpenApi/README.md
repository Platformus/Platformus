# Platformus.Content.Api.OpenApi

Describes the Platformus content API in the OpenAPI documents of the app: the objects of each class get their own
paths (e.g. "/api/v1/objects/products"), schemas, and filter parameters.

```csharp
builder.Services.AddOpenApi(options => options.AddPlatformusCoreApi().AddPlatformusContentApi());

// ...

app.MapOpenApi().RequireAuthorization();
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
