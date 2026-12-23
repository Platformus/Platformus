# Updating a Next.js site

A Next.js site caches the pages and the responses of the API, so it’s fast and doesn’t load the backend. This recipe
clears the cache at the moment when an editor saves something: the visitors never wait for a rebuild, and never see the
old content. It works the same way for any frontend with a cache.

## 1. Add the webhook to the backend

```csharp
builder.Services.AddPlatformusEvents(events => events.AddWebhook(
  builder.Configuration["Site:WebhookUrl"]!,
  builder.Configuration["Site:WebhookSecret"]
));
```

```json
"Site": {
  "WebhookUrl": "http://localhost:3000/api/revalidate",
  "WebhookSecret": "a-long-random-string"
}
```

Keep the secret of the production in an environment variable (`Site__WebhookSecret`), and give the same one to the site.

## 2. Tag the content

The site gets the content by one function, which caches it with a tag (`cacheComponents` must be on in the
configuration of Next.js):

```ts
// lib/api.ts
import 'server-only';
import { cacheLife, cacheTag } from 'next/cache';

export const contentTag = 'content';

export async function get<T>(path: string): Promise<T | null> {
  'use cache';
  cacheLife('max');
  cacheTag(contentTag);

  const response = await fetch(process.env.API_URL + path, { cache: 'no-store' });

  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`The API returned ${response.status} for ${path}.`);

  return (await response.json()) as T;
}
```

One tag for everything is enough for most of the sites. The content is related (a renamed category is on the cards of
all its posts), so clearing only the changed object leaves the old data on the other pages.

## 3. Receive the events

```ts
// app/api/revalidate/route.ts
import { createHmac, timingSafeEqual } from 'node:crypto';
import { revalidateTag } from 'next/cache';
import { contentTag } from '@/lib/api';

export async function POST(request: Request) {
  const body = await request.text();
  const signature = request.headers.get('X-Platformus-Signature') ?? '';

  if (!isValid(body, signature)) return new Response(null, { status: 401 });

  // The next request gets the new content, not the old one.
  revalidateTag(contentTag, { expire: 0 });
  return new Response(null, { status: 204 });
}

function isValid(body: string, signature: string): boolean {
  const secret = process.env.WEBHOOK_SECRET;

  if (!secret) return false;

  const expected = Buffer.from(`sha256=${createHmac('sha256', secret).update(body).digest('hex')}`);
  const actual = Buffer.from(signature);

  return expected.length === actual.length && timingSafeEqual(expected, actual);
}
```

Compute the signature of the raw body, before parsing it: the same JSON serialized again can differ by a character.

## 4. Check it

1. Open a page of the site, change its title in the admin panel, and refresh the page.
2. If the title is old, look at the log of the backend. “The request wasn't sent to …: status 401” means that the
   secrets differ, and “Connection refused” that the URL is wrong or the site isn’t running.

The site must be available from the backend. If it isn’t (e.g. the backend is on the local computer, and the site is on
Vercel), use a tunnel for the development.

## Only some events

The event name is in the `X-Platformus-Event-Name` header. E.g. skip the submissions of the forms, which don’t change
the content:

```ts
if (request.headers.get('X-Platformus-Event-Name') === 'FormSubmission.Created')
  return new Response(null, { status: 204 });
```

## See also

- [Webhooks](../events/webhooks.md)
- [Headless Blog](../samples/headless-blog.md), the complete site
- [A headless backend](../getting-started/headless-backend.md)
