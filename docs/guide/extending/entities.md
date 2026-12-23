# Entities

Your own entities get their API from [Magicalizer](https://docs.magicalizer.net/), the same way as the ones of
Platformus: you write the entity, its filter, its model, and its DTO, and the services and the endpoints are created
from them. The examples here are the products of the [Ecommerce](../samples/ecommerce.md) sample, with a category, a
photo, and the names in each culture.

## The layers

**The entity** is the table:

```csharp
public class Product : IEntity<int>
{
  public int Id { get; set; }
  public int CategoryId { get; set; }
  public string Slug { get; set; } = null!;
  public decimal Price { get; set; }
  public string? PhotoId { get; set; }
  public bool IsFeatured { get; set; }

  public virtual Category? Category { get; set; }
  public virtual Platformus.Core.Data.Entities.File? Photo { get; set; }
  public virtual ICollection<LocalizedProduct>? LocalizedProducts { get; set; }
}
```

**The filter** lists what the API can filter by (the conditions are the ones of
[Filtering objects](../http-api/filtering.md)):

```csharp
public class ProductFilter : IFilter
{
  public IntegerFilter? Id { get; set; }
  public CategoryFilter? Category { get; set; }
  public StringFilter? Slug { get; set; }
  public DecimalFilter? Price { get; set; }
  public BooleanFilter? IsFeatured { get; set; }
  public EnumerableFilter<LocalizedProductFilter>? LocalizedProducts { get; set; }
}
```

**The model** is what the services work with, and **the DTO** is what the API returns and accepts, with the policies of
its methods:

```csharp
[Magicalized("/api/v1/products")]
[AuthorizedOnly("Product.Get", HttpMethod.Get)]
[AuthorizedOnly("Product.Post", HttpMethod.Post)]
[AuthorizedOnly("Product.Put", HttpMethod.Put)]
[AuthorizedOnly("Product.Patch", HttpMethod.Patch)]
[AuthorizedOnly("Product.Delete", HttpMethod.Delete)]
public class Product : IDto<Domain.Models.Product>
{
  public int Id { get; set; }
  public Category? Category { get; set; }
  public string? Slug { get; set; }
  public decimal Price { get; set; }
  public string? PhotoId { get; set; }
  public File? Photo { get; set; }
  public bool IsFeatured { get; set; }
  public IEnumerable<LocalizedProduct>? LocalizedProducts { get; set; }
  // The constructors and ToModel map it to and from the model.
}
```

**The validator** checks the DTOs, both in the API and in the forms of the admin panel:

```csharp
public class ProductValidator : AbstractValidator<Product>
{
  public ProductValidator()
  {
    this.RuleFor(p => p.Category).NotNull();
    this.RuleFor(p => p.Slug).NotEmpty().MaximumLength(64).Matches(Patterns.Slug);
    this.RuleFor(p => p.Price).GreaterThanOrEqualTo(0);
  }
}
```

The layers are described in detail in the [Magicalizer documentation](https://docs.magicalizer.net).

## The API

The assemblies are listed in the [module](modules.md), so Magicalizer finds the DTO and creates the API at the path of
`Magicalized`: with the filtering, the sorting, the paging, the inclusion of the related entities, and the OpenAPI
description.

```http
GET /api/v1/products?category.id.equals=3&isfeatured.equals=true&sort=-price&include=photo,localizedproducts
```

The policies of the DTO are given the permissions, the ones of Platformus or [your
own](../access/permissions.md#your-own-permissions):

```csharp
builder.Services.AddAuthorization(options =>
  options.AddCrudPolicies<Api.Dto.Product>(Permissions.ContentView, Permissions.ContentManage)
);
```

## Files and localizations

- **A file** of the file manager is referred to by its ID (`PhotoId`) and the navigation property to
  `Platformus.Core.Data.Entities.File`, so the API includes it (`include=photo`) with its URL and alternative texts, and
  the admin panel chooses it with `ImageField`.
- **The localized values** (e.g. the names of the products) are in a separate entity with a row per culture
  (`LocalizedProduct` with `ProductId`, `CultureId`, and `Name`), as the ones of Platformus are.

## Events

The default service of an entity publishes no events, so a change of a product doesn’t clear the cached pages that show
it. Derive the service from `EventPublishingService` to publish them:

```csharp
public class ProductService : EventPublishingService<int, Data.Entities.Product, Product, ProductFilter>
{
  protected override IEnumerable<IInclusion<Product>> EventInclusions => [
    new InclusionBuilder<Product>().Add(p => p.LocalizedProducts).Build()
  ];

  public ProductService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.Product, ProductFilter>>? queryPrefilters = null, IValidator<Product>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }
}
```

Now each change publishes `Product.Created`, `Product.Edited`, or `Product.Deleted`: the caches are cleared, and the
handlers and the [webhooks](../events/webhooks.md) get the product. See
[Events](../events/events.md#the-events-of-your-own-entities).

## See also

- [Your first module](../getting-started/your-first-module.md), an entity step by step
- [Services](services.md), the logic of an entity
- [Users see only their own data](../recipes/own-data.md)
- [Building blocks](https://docs.magicalizer.net/guide/building-blocks/entities.html) of Magicalizer
