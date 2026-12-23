# Platformus.Content.Api

The REST API of the Platformus content: the objects of the classes defined in the admin panel (each class gets its own
API), the menus, the forms, and the data model.

```csharp
builder.Services.AddPlatformus(p => p.AddModule<ContentModule>());
```

[Platformus](https://platformus.net/) is a simple headless CMS for .NET developers: a ready admin panel built
with Blazor and Bootstrap and an API for your websites and apps. See the
[repository](https://github.com/Platformus/Platformus).
