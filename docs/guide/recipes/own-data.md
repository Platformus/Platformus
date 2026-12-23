# Users see only their own data

A customer sees their own addresses, orders, or bookings, and never the ones of the others, whatever IDs or filters they
send. The rule is written once, in a query prefilter, and works for each request of the entity.

The users here are the customers who [registered](registration.md) themselves, but it works for any user of Platformus.

## 1. The entity

An address belongs to a user:

[!code-csharp[](../../samples/Recipes/Data/Entities/Address.cs)]

The DTO doesn’t have the user, so a client can neither see nor set it. All its methods need the policy of the customers:

[!code-csharp[](../../samples/Recipes/Api/Dto/Address.cs)]

## 2. The current user

The ID of the user is in the token:

[!code-csharp[](../../samples/Recipes/Addresses/CurrentUser.cs)]

## 3. The prefilter

A prefilter is added to each query of the entity, before the filter of the request:

[!code-csharp[](../../samples/Recipes/Addresses/AddressPrefilter.cs)]

So a list has only the own addresses, and the address of another user is `404 Not Found` in `GET`, `PUT`, `PATCH`, and
`DELETE` alike, as if it didn’t exist.

## 4. The service

The service sets the owner, as the DTO can’t:

[!code-csharp[](../../samples/Recipes/Addresses/AddressService.cs)]

## 5. The registration

[!code-csharp[](../../samples/Recipes/Program.cs#OwnData)]

The service is found by itself, and the prefilter and the current user are registered.

## The staff

If the staff sees all the addresses in the admin panel, let them pass the prefilter, by the permission of their token:

```csharp
public bool IsStaff => this.httpContextAccessor.HttpContext?.User
  .HasClaim(ClaimTypes.Permission, Permissions.ContentManage) == true;
```

```csharp
if (this.currentUser.IsStaff)
  return query;
```

`ClaimTypes` is the one of `Platformus.Core.Shared`. The policies of the DTO must let both in: give the permissions by
`AddCrudPolicies`, and extend them with the policy of the customers by `ExtendPolicies`, see
[Permissions](../access/permissions.md#opening-the-api-to-others). The [Fitness App
Backend](../samples/fitness-app-backend.md) sample does exactly this.

> [!WARNING]
> The prefilter works in the services. A query of your own right to the `DbContext` must filter by the user itself. And
> don’t add such an entity to the paths of the [cache of the API](../http-api/caching.md#options): it’s shared by the
> users with the same permissions.

## Test it

The rule is worth a test: it’s the difference between a feature and a leak. This one checks each method, see
[Testing](testing.md):

[!code-csharp[](../../samples/Recipes.Tests/AddressTests.cs)]

## See also

- [Registration of the users](registration.md)
- [Own data](https://docs.magicalizer.net/guide/recipes/own-data.html) in the documentation of Magicalizer, with the
  relations between such entities
