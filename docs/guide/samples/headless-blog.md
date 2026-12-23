# Headless Blog

The Personal Blog with the site made as a separate app: the backend (Platformus without the website module) has the
content, the admin panel, and the API, and the site on Next.js gets the content by the API. So the site can be written
with any technology and hosted apart from the backend (e.g. on Vercel).

[Source code](https://github.com/Platformus/Platformus/tree/main/samples/HeadlessBlog)

![The Next.js site of the Headless Blog sample](../../images/screenshots/headless-site.png)

## Running

1. Run the `HeadlessBlog` project (the backend, at `http://localhost:5205`), the admin panel is at `/admin`
   (`admin@platformus.net`, `Platformus123!`).
2. Run the site (Node.js 20.9 or later) in the `HeadlessBlog.Web` folder:

   ```console
   npm install
   npm run dev
   ```

   The site is at `http://localhost:3000`.

## What it shows

- **The API open to anyone** for the classes of the site (their GET methods are open), and the menus and the forms
  opened by extending their policies.
- **The pages by their URLs**: the site gets the object of the requested URL (`/api/v1/objects?url=...`) and shows it
  with the template of its class.
- **The webhook**: every change is posted to the site, signed with the shared secret, and the site clears its cache at
  once (`app/api/revalidate/route.ts`).
- **The previews of the drafts**: the links of the admin panel lead to the site (`Website:BaseUrl` of the admin panel),
  and the site passes the token of the preview to the API.
- **The forms submitted to the API** (`/api/v1/form-submissions`), rendered from their fields.
- **The preset image sizes** (`Images:Sizes`), as the site builds the URLs of the images itself.

## See also

- [A headless backend](../getting-started/headless-backend.md)
- [Updating a Next.js site](../recipes/nextjs-revalidation.md)
