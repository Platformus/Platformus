# Lists

A page shows its own object, and the lists of other objects (the latest posts on the home page, a page of the blog with
the filters, the products of a category) are got by `ObjectService`, usually in a view component.

![A list of the posts with the categories](../../images/screenshots/website-blog-list.png)

## The latest posts

```csharp
public class LatestPostsViewComponent(ObjectService objectService) : ViewComponent
{
  public async Task<IViewComponentResult> InvokeAsync()
  {
    IEnumerable<PostPreviewViewModel> posts = await objectService.GetAllAsync<PostPreviewViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      sort: "-publicationDate",
      limit: 3,
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(posts);
  }
}
```

```cshtml
@await Component.InvokeAsync("LatestPosts")
```

The objects are got as the instances of the view models, the same way as the models of the pages: only the members of
the type are loaded. Filter by `IsPublished`, as the service returns the drafts too.

## Filters and paging

The members are filtered by their codes, with the filters of [Magicalizer](https://magicalizer.net) (the same
conditions as in the API, see [Filtering objects](../http-api/filtering.md)):

```csharp
ObjectFilter filter = new ObjectFilter {
  Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
  IsPublished = new BooleanFilter { Equals = true },
  Members = new Dictionary<string, IFilter> {
    ["Category"] = new IntegerFilter { Equals = categoryId },
    ["PublicationDate"] = new DateTimeFilter { From = new DateTime(2026, 1, 1) }
  }
};

int count = await objectService.CountAsync(filter);
IEnumerable<PostPreviewViewModel> posts = await objectService.GetAllAsync<PostPreviewViewModel>(
  filter, sort: "-publicationDate", offset: (page - 1) * PageSize, limit: PageSize
);
```

The page, the category, and the other parameters are usually in the query string (e.g. `/blog?category=5&page=2`), and
the cached pages vary by it.

> [!TIP]
> Make the preview model of a list small (e.g. the title, the URL, the cover, and the date): the members that aren’t in
> it aren’t loaded, so the bodies of the posts aren’t read for a list.

## See also

- [Search on the site](../recipes/site-search.md)
- [Services](../extending/services.md#the-objects)
- [Caching pages](caching.md)
