using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace App.Comments;

public class CommentsViewComponent : ViewComponent
{
  private readonly ObjectService objectService;

  public CommentsViewComponent(ObjectService objectService)
  {
    this.objectService = objectService;
  }

  public async Task<IViewComponentResult> InvokeAsync(int postId)
  {
    IEnumerable<CommentViewModel> comments = await this.objectService.GetAllAsync<CommentViewModel>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Comment" } },
        IsPublished = new BooleanFilter { Equals = true },
        Members = new Dictionary<string, IFilter> { ["Post"] = new IntegerFilter { Equals = postId } }
      },
      sort: "created",
      limit: 100,
      cancellationToken: this.HttpContext.RequestAborted
    );

    return this.View(comments);
  }
}
