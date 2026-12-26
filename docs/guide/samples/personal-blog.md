# Personal Blog

The Personal Website with a blog: the latest posts on the home page, the blog page with the categories, the tags, and
the paging, and the posts with the comments, in English and Ukrainian.

[Live demo](https://personal-blog-demo.platformus.net/) · [Source code](https://github.com/Platformus/Platformus-Sample-Personal-Blog)

![The blog of the Personal Blog sample](../../images/screenshots/sample-personal-blog.png)

## Running

Run the `PersonalBlog` project. The site is at `/`, the blog is at `/en/blog`, the RSS feed is at `/blog/rss.xml`, and
the admin panel is at `/admin` (`admin@platformus.net`, `Platformus123!`).

The live demo has the same admin panel, with the same email and password. Its content is reset regularly.

## What it shows

- **The pages of a class**: each post has a URL and is rendered with `Views/Post.cshtml`, the category and the tags
  (a relation with several values) are mapped to their view models with the post.
- **Lists with filters and paging**: the `Posts` view component shows a page of the posts filtered by the category
  and the tag from the query string (`/en/blog?category=5&tag=12&page=2`), and the cached pages vary by it.
- **Small preview models**: the lists load `PostPreviewViewModel` without the content, so the bodies of the posts
  aren’t read.
- **The comments**: a form with its own handler (`FormHandlers/CommentFormHandler.cs`) creates the comment of the post.
- **The RSS feed** of the posts.

## See also

- [Lists](../website/lists.md)
- [Comments of the visitors](../recipes/comments.md)
- [Headless Blog](headless-blog.md), the same blog with a Next.js site
