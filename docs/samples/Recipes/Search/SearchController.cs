using System.Globalization;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data.Entities;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;

namespace App.Search;

[Route("search")]
public class SearchController : Controller
{
  private const int Limit = 20;
  private static readonly string[] SearchedMembers = ["Title", "Content"];

  private readonly DbContext dbContext;
  private readonly ObjectService objectService;

  public SearchController(DbContext dbContext, ObjectService objectService)
  {
    this.dbContext = dbContext;
    this.objectService = objectService;
  }

  [HttpGet]
  public async Task<IActionResult> IndexAsync([FromQuery] string? query, CancellationToken cancellationToken)
  {
    string text = query?.Trim() ?? string.Empty;

    // The short queries match almost everything.
    if (text.Length < 3)
      return this.View("Index", Array.Empty<PostViewModel>());

    string cultureId = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    List<int> ids = await this.dbContext.Set<Property>()
      .Where(p => p.Object!.IsPublished && p.Object.Class!.Code == "Post" && SearchedMembers.Contains(p.Member!.Code))
      .Where(p => p.LocalizedProperties!.Any(lp => lp.CultureId == cultureId && lp.StringValue!.Contains(text)))
      .Select(p => p.ObjectId)
      .Distinct()
      .Take(Limit)
      .ToListAsync(cancellationToken);

    if (ids.Count == 0)
      return this.View("Index", Array.Empty<PostViewModel>());

    IEnumerable<PostViewModel> posts = await this.objectService.GetAllAsync<PostViewModel>(
      new ObjectFilter {
        Id = new IntegerFilter { In = ids },
        Class = new ClassFilter { Code = new StringFilter { Equals = "Post" } },
        IsPublished = new BooleanFilter { Equals = true }
      },
      sort: "title",
      cancellationToken: cancellationToken
    );

    return this.View("Index", posts);
  }
}
