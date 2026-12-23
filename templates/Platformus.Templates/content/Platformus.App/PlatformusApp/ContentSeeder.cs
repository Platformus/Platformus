using System.Text.Json;
using Magicalizer.Filters.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data.Entities;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.FileStorage;

namespace PlatformusApp;

/// <summary>
/// Creates the content of the website on the first start (if there are no classes yet): the page class and the welcome
/// page with the logo. Both are ordinary content, so they are changed or removed in the admin panel.
/// </summary>
public class ContentSeeder
{
  private readonly DbContext dbContext;
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;
  private readonly IFileService fileService;
  private readonly FileUrlBuilder fileUrlBuilder;

  public ContentSeeder(DbContext dbContext, ClassCache classCache, ObjectService objectService, IFileService fileService, FileUrlBuilder fileUrlBuilder)
  {
    this.dbContext = dbContext;
    this.classCache = classCache;
    this.objectService = objectService;
    this.fileService = fileService;
    this.fileUrlBuilder = fileUrlBuilder;
  }

  public async Task SeedAsync(CancellationToken cancellationToken = default)
  {
    if (await this.dbContext.Set<Class>().AnyAsync(cancellationToken)) return;

    await this.dbContext.InTransactionAsync(async () => {
      await this.CreatePageClassAsync(cancellationToken);
      await this.CreateWelcomePageAsync(cancellationToken);
    }, cancellationToken);
  }

  // A page has the URL, so it's rendered with "Views/Page.cshtml" (the view of its class). The texts are localizable,
  // so they are set in each culture created in the admin panel (English is created by Platformus).
  private async Task CreatePageClassAsync(CancellationToken cancellationToken)
  {
    this.dbContext.Add(new Class {
      Name = "Page",
      PluralName = "Pages",
      Code = "Page",
      Slug = "pages",
      IsShownInMenu = true,
      Icon = "file-earmark-text",
      Position = 100,
      Members = [
        CreateMember("Url", "URL", MemberTypes.Url, 1, isShownInList: true, parameters: Parameters(isRequired: true)),
        CreateMember("Title", "Title", MemberTypes.SingleLinePlainText, 2, isLocalizable: true, isTitle: true, isShownInList: true, isFilterable: true, parameters: Parameters(isRequired: true, maxLength: 128)),
        CreateMember("MetaDescription", "META description", MemberTypes.MultilinePlainText, 3, isLocalizable: true, parameters: Parameters(maxLength: 512)),
        CreateMember("Content", "Content", MemberTypes.Html, 4, isLocalizable: true)
      ]
    });

    await this.dbContext.SaveChangesAsync(cancellationToken);

    // The objects are created by the services, they must get the classes from the database, not the tracked ones.
    this.dbContext.ChangeTracker.Clear();
    await this.classCache.ClearAsync();
  }

  // The welcome page is the home one ("/"), its content (the logo, the features, and the links) is plain HTML, written
  // in the rich text editor of the admin panel.
  private async Task CreateWelcomePageAsync(CancellationToken cancellationToken)
  {
    string? logoUrl = await this.CreateFileAsync("platformus.svg", "Platformus logo", cancellationToken);
    string[] features = ["Classes and objects", "Pages", "Forms", "Menus", "Files and images", "Cultures", "REST API", "Admin panel"];
    string content =
      (logoUrl == null ? string.Empty : $"<p><img src=\"{logoUrl}\" alt=\"Platformus logo\" width=\"96\" height=\"96\"></p>") +
      "<p class=\"lead\">Your Platformus website is running. This page is the content of the “Page” class: edit it, or create " +
      "your own classes and pages, in the admin panel.</p>" +
      $"<p>{string.Concat(features.Select(f => $"<span class=\"badge rounded-pill text-bg-light border me-1\">{f}</span>"))}</p>" +
      "<p><a class=\"btn btn-primary me-2\" href=\"/admin\">Open the admin panel</a>" +
      "<a class=\"btn btn-outline-secondary\" href=\"https://platformus.net/\">Read the documentation</a></p>";

    Platformus.Content.Domain.Models.Class @class = (await this.classCache.GetAsync(new ClassFilter { Code = new StringFilter { Equals = "Page" } }, cancellationToken))!;

    await this.objectService.CreateAsync(@class, new Dictionary<string, JsonElement> {
      ["Url"] = JsonSerializer.SerializeToElement("/"),
      ["Title"] = Localized("Welcome to Platformus"),
      ["MetaDescription"] = Localized("The website on Platformus, the open source CMS on ASP.NET Core."),
      ["Content"] = Localized(content)
    }, ObjectService.AllCultures, isPublished: true, cancellationToken);
  }

  // The file from the "Seed" folder is uploaded to the root folder of the file manager. Returns its URL, or null if it
  // isn't found.
  private async Task<string?> CreateFileAsync(string name, string alt, CancellationToken cancellationToken)
  {
    string path = Path.Combine(AppContext.BaseDirectory, "Seed", name);

    if (!System.IO.File.Exists(path))
      return null;

    await using FileStream stream = System.IO.File.OpenRead(path);
    Platformus.Core.Domain.Models.File file = await this.fileService.CreateAsync(
      new Platformus.Core.Domain.Models.File { Name = name },
      stream,
      cancellationToken
    );

    file.LocalizedFiles = [
      new Platformus.Core.Domain.Models.LocalizedFile { Culture = new Platformus.Core.Domain.Models.Culture { Id = "en" }, Alt = alt }
    ];

    await this.fileService.EditAsync(file, cancellationToken);
    return this.fileUrlBuilder.GetUrl(file.Id, file.Name!);
  }

  private static Member CreateMember(string code, string name, string memberTypeId, int position, bool isLocalizable = false, bool isTitle = false, bool isShownInList = false, bool isFilterable = false, string? parameters = null)
  {
    return new Member {
      Name = name,
      Code = code,
      MemberTypeId = memberTypeId,
      IsTitle = isTitle,
      IsShownInList = isShownInList,
      IsFilterable = isFilterable,
      Parameters = parameters,
      IsLocalizable = isLocalizable,
      Position = position
    };
  }

  private static string? Parameters(bool isRequired = false, int? maxLength = null)
  {
    Dictionary<string, object> parameters = [];

    if (isRequired)
      parameters[MemberTypeParameters.IsRequired] = true;

    if (maxLength != null)
      parameters[MemberTypeParameters.MaxLength] = maxLength;

    return parameters.Count == 0 ? null : JsonSerializer.Serialize(parameters);
  }

  // The value of a localizable member in English (the only culture on the first start).
  private static JsonElement Localized(string en)
  {
    return JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["en"] = en });
  }
}
