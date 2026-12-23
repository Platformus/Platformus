# Comments of the visitors

The visitors comment on the posts, the editors check the comments and publish them. The comments are objects, the form
is made in the admin panel, and the only code is a form handler: the built-in **Create object** doesn’t know which post
the form is on.

## 1. Create the class

| Class | Members |
|---|---|
| Comment (`Comment`, `comments`) | `Post`: a relation to the posts, required, used as a filter. `Name`: a single line plain text, required. `Text`: a multiline plain text, required |

The relation is filterable, so the list of the comments in the admin panel is filtered by a post, and the page of a post
links to its comments.

## 2. Write the handler

The website posts the URL of the page along with the form, in the `_origin` value, and the post is found by it:

[!code-csharp[](../../samples/Recipes/Comments/CommentFormHandler.cs)]

[!code-csharp[](../../samples/Recipes/Program.cs#Comments)]

The comments are created as drafts. To publish them at once, pass `isPublished: true`.

> [!NOTE]
> If the URLs of the site start with the culture (`/uk/blog/first-flight`), remove it from the origin before looking for
> the post: the URLs of the objects are without it.

## 3. Create the form

In **Content → Forms**, create a form with the code `Comment`, the fields `Name` (a text box) and `Text` (a text area),
and the **Comment on the post** handler. Leave the URL after submission empty, so the visitor returns to the post.

## 4. Show the comments

A view component gets the published comments of a post:

[!code-csharp[](../../samples/Recipes/Comments/CommentsViewComponent.cs)]

[!code-cshtml[](../../samples/Recipes/Views/Shared/Components/Comments/Default.cshtml)]

And the view of the post shows them with the form:

[!code-cshtml[](../../samples/Recipes/Views/Post.cshtml)]

Razor encodes the text, so a comment can’t add HTML to the page. When an editor publishes a comment, the cached page is
cleared, and the visitors see it.

## With another frontend

A frontend passes the post itself: add a field `Post` to the form (a text box), send its ID with the submission, and
read it from `submission.Values` in the handler. Check there that the post exists and is published, as the visitors can
send anything.

## See also

- [Form handlers](../extending/form-handlers.md)
- [Showing menus and forms](../website/menus-and-forms.md), the markup of the form
- [Personal Blog](../samples/personal-blog.md), the sample with the comments
