using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Filters.Abstractions;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Website;

namespace App.Comments;

public class CommentFormHandler : IFormHandler
{
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;

  public string Name => "Comment on the post";
  public IEnumerable<FormHandlerParameter> Parameters => [];

  public CommentFormHandler(IHttpContextAccessor httpContextAccessor, ClassCache classCache, ObjectService objectService)
  {
    this.httpContextAccessor = httpContextAccessor;
    this.classCache = classCache;
    this.objectService = objectService;
  }

  public IEnumerable<string> GetParameterErrors(string? parameters) => [];

  public async Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default)
  {
    PostReference post = await this.GetPostAsync(cancellationToken)
      ?? throw new ValidationException([new ValidationFailure("Text", "The post isn't found.")]);

    Platformus.Content.Domain.Models.Class @class = (await this.classCache.GetAsync(
      new ClassFilter { Code = new StringFilter { Equals = "Comment" } }, cancellationToken
    ))!;

    await this.objectService.CreateAsync(@class, new Dictionary<string, JsonElement> {
      ["Post"] = JsonSerializer.SerializeToElement(post.Id),
      ["Name"] = JsonSerializer.SerializeToElement(submission.Values.GetValueOrDefault("Name")),
      ["Text"] = JsonSerializer.SerializeToElement(submission.Values.GetValueOrDefault("Text"))
    }, isPublished: false, cancellationToken: cancellationToken);
  }

  // The website posts the URL of the page the form is on, it's the URL of the post.
  private async Task<PostReference?> GetPostAsync(CancellationToken cancellationToken)
  {
    string? origin = this.httpContextAccessor.HttpContext?.Request.Form[WebsiteController.OriginKey];

    if (string.IsNullOrEmpty(origin))
      return null;

    IEnumerable<PostReference> posts = await this.objectService.GetAllAsync<PostReference>(
      new ObjectFilter {
        Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
        Url = origin.Split('?', '#')[0],
        IsPublished = new BooleanFilter { Equals = true }
      },
      cancellationToken: cancellationToken
    );

    return posts.FirstOrDefault();
  }
}
