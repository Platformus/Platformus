# A headless backend

Platformus doesn’t need the built-in website: a site in Next.js, React, or Vue, or a mobile app gets the content by the
API instead. This page sets such a backend up: it opens the content to the frontend, gets it, shows the drafts, and
tells the frontend about the changes. The [Headless Blog](../samples/headless-blog.md) sample is the same with a
complete Next.js site.

## 1. Remove the website

Create the application by the [template](installation.md), then remove the website module (`WebsiteModule`,
`UsePlatformusWebsite`, `UseOutputCache`, and `MapPlatformusWebsite`), and the `Views` and `ViewModels` folders:

```csharp
builder.Services.AddPlatformus(p => p
  .AddModule<InstallationModule>()
  .AddModule<ContentModule>()
);

builder.Services.AddPlatformusFiles();

// ...

app.UsePlatformusAdmin();
app.UseStaticFiles();
app.UseRequestLocalization();
app.UseRouting();
app.UsePlatformusCoreApi();
app.MapPlatformusFiles();

// There is no site here, the root leads to the admin panel.
app.MapGet("/", () => Results.Redirect("/admin"));
app.Run();
```

## 2. Open the content

The API serves nothing to anonymous users by default. On the page of each class the frontend needs (**Configuration →
Classes**), choose **Anyone** for **GET**:

![The API methods of a class](../../images/screenshots/admin-class-api.png)

A class that is included by others (e.g. the categories of the posts) needs it too, otherwise `include=category` is
`403 Forbidden`.

The menus and the forms aren’t classes, so they are opened in the code, see
[Getting menus and forms](../http-api/menus-and-forms.md#access).

> [!TIP]
> To keep the content closed, leave the methods by permission, and give the frontend an [API key](../access/api-keys.md)
> with the **View content** permission. Use it on the server side only: anyone can read it from the scripts of a page.

## 3. Get the content

The objects of a class are at its slug, with the paging in the headers:

```http
GET /api/v1/objects/posts?culture=en&fields=title,url&sort=-publicationdate&offset=0&limit=10
```

```http
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Paging-Total-Count: 1
Paging-Offset: 0
Paging-Limit: 10

[{ "id": 4, "classCode": "Post", "url": "/blog/first-flight", "title": "First flight" }]
```

A site with its own routing gets the page by its URL, so it doesn’t need to know the class:

```http
GET /api/v1/objects?url=/blog/first-flight&culture=en
```

The `classCode` of the result tells which template of the site shows it. In JavaScript:

```js
const templates = { Post: PostPage, Page: Page };

export async function getPage(url, culture) {
  const query = new URLSearchParams({ url, culture });
  const response = await fetch(`${process.env.API_URL}/api/v1/objects?${query}`);

  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`The API returned ${response.status}.`);

  const object = await response.json();

  return { object, template: templates[object.classCode] };
}
```

## 4. Show the drafts

A draft isn’t served to anonymous users. **Open** on the page of a draft in the admin panel opens it on your site with a
preview token (e.g. `/blog/first-flight?preview=1798015045.aQfk...`), and the site passes the token to the API:

```http
GET /api/v1/objects?url=/blog/first-flight&culture=en&preview=1798015045.aQfk...
```

The admin panel needs the address of the site for these links, in `wwwroot/appsettings.json` of the admin project:

```json
"Website": {
  "BaseUrl": "https://www.example.com"
}
```

## 5. Update the site at once

A site usually caches the content. A webhook tells it about each change, so it clears the cache at once:

```csharp
builder.Services.AddPlatformusEvents(events => events.AddWebhook(
  builder.Configuration["Site:WebhookUrl"]!,
  builder.Configuration["Site:WebhookSecret"]
));
```

The request is signed with the secret, and has the event and the changed object. How to receive it is in
[Updating a Next.js site](../recipes/nextjs-revalidation.md).

![The site of the Headless Blog sample](../../images/screenshots/headless-site.png)

## Next

- [HTTP API](../http-api/overview.md) and [Errors](../http-api/errors.md) of the API
- [Authentication](../http-api/authentication.md), with the CORS for the requests from the browser
- [OpenAPI](../http-api/openapi.md), to generate a typed client
- [Your first module](your-first-module.md)
