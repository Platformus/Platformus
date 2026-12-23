# Events

A change of the content publishes an event: an object is created, a menu is edited, a form is submitted. Platformus
clears the caches by the events, and your code handles them too: updates a search index, notifies the staff, or tells
another app by a [webhook](webhooks.md).

## The events

| Event | When | Clears the caches |
|---|---|:-:|
| `Object.Created`, `Object.Edited`, `Object.Deleted` | An object is changed, published, or unpublished | ✓ |
| `Class.*`, `Member.*`, `ClassApiMethod.*` | The data model is changed | ✓ |
| `Menu.*`, `MenuItem.*` | A menu is changed | ✓ |
| `Form.*`, `Field.*`, `FieldOption.*`, `FormHandler.*` | A form is changed | ✓ |
| `File.*` | A file or a folder is changed | ✓ |
| `Culture.*` | A culture is changed | ✓ |
| `FormSubmission.Created` | A visitor submitted a form | |
| `{Model}.*` | Your own entity is changed, if its service publishes the events (see below) | ✓ |

`*` is `Created`, `Edited`, or `Deleted`. The users, the roles, and the configurations publish no events.

The events are published by the services, so it doesn’t matter whether a change is made in the admin panel, by the API,
or by your code. They are handled after the changes are saved (after the commit, if there is a transaction), so a
handler never sees the changes that are rolled back.

## Handling an event

A handler gets all the events and picks the ones it needs:

[!code-csharp[](../../samples/Recipes/Events/PostChangesHandler.cs)]

[!code-csharp[](../../samples/Recipes/Program.cs#Events)]

- `ModelEvent<TModel>` has the action and the model: the created or edited one as it’s saved, the deleted one as it was.
  The types are the models of `Platformus.Content.Domain.Models` and `Platformus.Core.Domain.Models`.
- The model of an object has its properties and the ID of the class. Its values are easier to get by
  [`ObjectService`](../extending/services.md#the-objects).
- A handler is a scoped service, so it can use the database context and the other services.
- An exception in a handler is logged and doesn’t break the request or the other handlers.

> [!TIP]
> The handlers run within the request that made the change. Queue the long work (e.g. sending the emails to all the
> subscribers) to a background service.

## The events of your own entities

An entity [built by Magicalizer](../extending/entities.md) publishes no events by default. Derive its service from
`EventPublishingService` instead of `Service`:

[!code-csharp[](../../samples/Bookings/MyWebsite/Services/BookingService.cs)]

Now `Booking.Created`, `Booking.Edited`, and `Booking.Deleted` are published by themselves.

| Override | Why |
|---|---|
| `AffectsContent` | Return `false` if the entity isn’t shown on the site (e.g. the orders), so its changes don’t clear the caches |
| `EventInclusions` | The relations that are loaded for the event, e.g. the localizations |

A method of the service that changes the data its own way publishes the event itself:
`await this.PublishAsync(ModelEventAction.Edited, id)`.

## Your own events

What isn’t a change of a model (e.g. a payment) is any `IEvent`:

```csharp
public record OrderPaid(int OrderId, decimal Total) : IEvent
{
  public string Name => "Order.Paid";
  public bool AffectsContent => false;
}
```

It’s published by `IEventPublisher`, and gets to the handlers and the webhooks as the others:

```csharp
await this.eventPublisher.PublishAsync(new OrderPaid(order.Id, order.Total));
```

`AffectsContent` tells whether the caches of the pages and the API are cleared.

## Transactions

Inside a transaction, the events wait for the commit. Use `InTransactionAsync` for that, not the transactions of EF
Core:

```csharp
await this.dbContext.InTransactionAsync(async () => {
  await this.orderService.CreateAsync(order, cancellationToken);
  await this.stockService.TakeAsync(order, cancellationToken);
}, cancellationToken);
```

With `BeginTransactionAsync`, publishing an event is an exception, as it couldn’t know when the transaction is
committed.

## See also

- [Webhooks](webhooks.md)
- [Entities](../extending/entities.md) and [Services](../extending/services.md)
- [Caching pages](../website/caching.md)
