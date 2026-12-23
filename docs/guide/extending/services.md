# Services

The API, the website, and the admin panel work by the services, and your code uses the same ones: in the controllers,
the form handlers, the background jobs. The changes made by the services are validated and publish the
[events](../events/events.md), so the caches and the webhooks know about them.

| Service | What it works with |
|---|---|
| `ObjectService` | The objects of the classes |
| `ClassCache` | The classes with their members, from the memory |
| `IFileService` | The files and the folders |
| `IService<TKey, TModel, TFilter>` | Any other model of Platformus (menus, forms, users), and your own ones |
| `IEmailSender` | The emails |
| `IEventPublisher` | The [events](../events/events.md) |

All of them are scoped, so outside of a request (e.g. in a `BackgroundService`) create a scope first.

## The objects

`ObjectService` gets the objects as your own types: the properties match the codes of the members ignoring case, and
only the members of the type are loaded:

```csharp
public class PostPreview
{
  public int Id { get; set; }
  public string? Url { get; set; }
  public string? Title { get; set; }
}
```

```csharp
IEnumerable<PostPreview> posts = await this.objectService.GetAllAsync<PostPreview>(
  new ObjectFilter {
    Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
    IsPublished = new BooleanFilter { Equals = true },
    Members = new Dictionary<string, IFilter> { ["Category"] = new IntegerFilter { Equals = 5 } }
  },
  sort: "-publicationDate",
  limit: 10,
  cancellationToken: cancellationToken
);
```

> [!IMPORTANT]
> The service doesn’t check the permissions, and returns the drafts too. Filter by `IsPublished` for the visitors.

The localizable values are in the current culture, or in the one of the `cultureId` parameter.

An object is created from the JSON values, the same as the ones of the API, or from an instance of your type:

```csharp
Class @class = (await this.classCache.GetAsync(
  new ClassFilter { Code = new StringFilter { Equals = "Post" } }, cancellationToken
))!;

await this.objectService.CreateAsync(@class, new Dictionary<string, JsonElement> {
  ["url"] = JsonSerializer.SerializeToElement("/blog/first-flight"),
  ["title"] = JsonSerializer.SerializeToElement(new { en = "First flight", uk = "Перший політ" })
}, ObjectService.AllCultures, isPublished: true, cancellationToken);
```

| Method | What it does |
|---|---|
| `GetAllAsync`, `CountAsync`, `GetByIdAsync` | Get the objects |
| `GetObjectAtUrlAsync` | Finds the object and the class of a URL |
| `CreateAsync` | Creates an object |
| `EditAsync` | Changes the values that are passed, as `PATCH` of the API |
| `ReplaceAsync` | Changes the values that are passed and clears the others, as `PUT` |
| `DeleteAsync` | Deletes an object |

## The files

```csharp
File? folder = await this.fileService.GetOrCreateFolderAsync("blog/2026", cancellationToken);

await using FileStream stream = System.IO.File.OpenRead(path);
File file = await this.fileService.CreateAsync(new File { Parent = folder, Name = "cover.jpg" }, stream, cancellationToken);
string url = this.fileUrlBuilder.GetUrl(file.Id, file.Name);
```

`File` is the model of `Platformus.Core.Domain.Models`. The ID of the file is the value of a file or image member.

## Your own services

The service of an entity is created by Magicalizer. To add the logic, derive your own one, and it’s used instead,
without a registration:

[!code-csharp[](../../samples/Recipes/Addresses/AddressService.cs)]

The base class is `Service`, or `EventPublishingService` if the changes have to publish the events. A new method can be
called by your own controller: inject the class itself.

## Errors

Report an invalid value by a `ValidationException` with the name of the property. The API returns it as
`400 Bad Request`, and the form of the admin panel shows it next to the field:

```csharp
if (await this.IsFullAsync(booking.Date, cancellationToken))
  throw new ValidationException([new ValidationFailure(nameof(booking.Date), "There are no free tables.")]);
```

## Transactions

Several changes that must be saved together are wrapped by `InTransactionAsync`. If anything fails, nothing is saved,
and no events are published:

```csharp
await this.dbContext.InTransactionAsync(async () => {
  await this.bookingService.CreateAsync(booking, cancellationToken);
  await this.objectService.CreateAsync(@class, values, cancellationToken: cancellationToken);
}, cancellationToken);
```

## See also

- [Entities](entities.md)
- [Events](../events/events.md)
- [Custom services](https://docs.magicalizer.net/guide/customization/custom-services.html) of Magicalizer
