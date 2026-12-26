# Personal Website

A one-page personal website: the hero with the photo, the sections (about, projects, contacts), the skills, the
projects, the social links, and the feedback form, in English and Ukrainian. It’s the simplest sample: everything is
content, and the code is only the views.

[Live demo](https://personal-website-demo.platformus.net/) · [Source code](https://github.com/Platformus/Platformus-Sample-Personal-Website)

![The Personal Website sample](../../images/screenshots/sample-personal-website.png)

## Running

Run the `PersonalWebsite` project. On the first start it creates the SQLite database, the administrator, and the
content, then:

- the site is at `/` (it redirects to `/en` or `/uk` by the language of the browser);
- the admin panel is at `/admin`, log in as `admin@platformus.net` with the password `Platformus123!`.

The live demo has the same admin panel, with the same email and password. Its content is reset regularly.

## What it shows

- **A singleton page**: the home page is the only object of the `HomePage` class with the URL `/`, rendered with
  `Views/HomePage.cshtml` and its model `HomePageViewModel`.
- **Relations in the order set by the editors**: the home page refers to its sections and projects, so they are shown
  in that order.
- **A list by a view component**: the skills aren’t related to the home page, the `Skills` view component loads all
  the published ones with `ObjectService`.
- **The menu and the form** of Platformus, with their views replaced by the Bootstrap ones.
- **The image tag helper** for the photo, resized on the fly.
- **The object form handler**: the feedback form saves the messages as the objects of the `Message` class, and the
  visitor sees the “message sent” page.
- **The culture in the URLs** (`UseCultureSegment`) and the culture switch.

## See also

- [Pages and views](../website/pages-and-views.md)
- [Personal Blog](personal-blog.md)
