# Webhooks

A webhook posts the [events](events.md) to a URL, so another app knows about the changes at once: a static site is
rebuilt, a frontend clears its cache, a CRM gets a new request.

## Adding a webhook

```csharp
builder.Services.AddPlatformusEvents(events => events.AddWebhook(
  "https://www.example.com/api/revalidate",
  builder.Configuration["Site:WebhookSecret"]
));
```

Several webhooks are added one by one, and each one gets all the events. The secret signs the requests, keep it out of
the source code.

## The request

```http
POST /api/revalidate
Content-Type: application/json; charset=utf-8
X-Platformus-Event-Id: f7a4a54a-2412-48c6-97ac-49d1e8e9a762
X-Platformus-Event-Name: Object.Edited
X-Platformus-Signature: sha256=e7f139256b330aa24d6ac1ded0b1090d220fd74a0fcce0786c4f906e4ce7f4e8

{
  "id": "f7a4a54a-2412-48c6-97ac-49d1e8e9a762",
  "name": "Object.Edited",
  "occurred": "2026-12-21T10:30:00Z",
  "data": {
    "classSlug": "posts",
    "id": 42,
    "cultures": {
      "en": { "id": 42, "classCode": "Post", "isPublished": true, "url": "/blog/first-flight", "title": "First flight" },
      "uk": { "id": 42, "classCode": "Post", "isPublished": true, "url": "/blog/first-flight", "title": "Перший політ" }
    }
  }
}
```

| Header | What it is |
|---|---|
| `X-Platformus-Event-Id` | The ID of the event, the same for the repeated requests, so the receiver can skip the duplicates |
| `X-Platformus-Event-Name` | The name of the event |
| `X-Platformus-Signature` | `sha256=` and the HMAC-SHA256 of the body with the secret, in lowercase hex. It’s sent if the webhook has a secret |

## The data

| Event | `data` |
|---|---|
| `Object.Created`, `Object.Edited` | `classSlug`, `id`, and the object in each culture, as the API returns it. The drafts are sent too, check `isPublished` |
| `Object.Deleted` | `classSlug` and `id` only |
| `FormSubmission.Created` | `formCode`, `values` by the codes of the fields, and `filenames` |
| The other models of Platformus, and yours | The DTO of the model, as the API returns it. A model without a DTO isn’t sent |
| Your own `IEvent` | Its properties |

To send something else for an event, implement `IEventDataProvider`. The first provider that returns the data is used:

```csharp
public class BookingDataProvider : IEventDataProvider
{
  public Task<object?> GetDataAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    return Task.FromResult<object?>(@event is ModelEvent<Booking> e ? new { e.Model.Id, e.Model.Date } : null);
  }
}
```

```csharp
builder.Services.AddScoped<IEventDataProvider, BookingDataProvider>();
```

## Checking the signature

Anyone can send a request to the URL, so the receiver computes the signature of the raw body and compares it. In
ASP.NET Core:

```csharp
app.MapPost("/platformus-events", async (HttpRequest request, IConfiguration configuration) => {
  using MemoryStream body = new MemoryStream();

  await request.Body.CopyToAsync(body);

  byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(configuration["WebhookSecret"]!), body.ToArray());
  string signature = $"sha256={Convert.ToHexStringLower(hash)}";

  if (!CryptographicOperations.FixedTimeEquals(
    Encoding.ASCII.GetBytes(signature),
    Encoding.ASCII.GetBytes(request.Headers["X-Platformus-Signature"].ToString())
  ))
    return Results.Unauthorized();

  // Handle the event.
  return Results.NoContent();
});
```

The same in JavaScript is in [Updating a Next.js site](../recipes/nextjs-revalidation.md).

## Delivery

The requests are sent in the background, so a slow webhook doesn’t slow the editors down. A response other than `2xx` is
a failure: the request is repeated after 10 seconds, 1 minute, and 10 minutes, then it’s dropped. Each failure is
logged:

```text
The request wasn't sent to https://www.example.com/api/revalidate: status 500. It will be sent again in 00:00:10.
```

The delays are set in seconds, an empty list turns the repeats off:

```json
"Webhooks": {
  "RetryDelays": [ 5, 30, 300 ]
}
```

- The requests are sent independently, so they can come in another order. Compare `occurred`, or get the current state
  by the API.
- The requests wait in the memory: the ones that aren’t sent yet are lost when the application stops. If a loss matters,
  synchronize by the API from time to time too (`modified.from` of the [filters](../http-api/filtering.md)).

## See also

- [Events](events.md)
- [Updating a Next.js site](../recipes/nextjs-revalidation.md)
