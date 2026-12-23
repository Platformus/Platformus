using System.Text.Json;
using Magicalizer.Filters.Abstractions;
using Platformus.Content.Domain.Services;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Services.Abstractions;

namespace App.Import;

public class PostImporter
{
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;
  private readonly IFileService fileService;
  private readonly ILogger<PostImporter> logger;

  public PostImporter(ClassCache classCache, ObjectService objectService, IFileService fileService, ILogger<PostImporter> logger)
  {
    this.classCache = classCache;
    this.objectService = objectService;
    this.fileService = fileService;
    this.logger = logger;
  }

  public async Task ImportAsync(string path, CancellationToken cancellationToken = default)
  {
    await using FileStream stream = File.OpenRead(path);
    List<ImportedPost> posts = (await JsonSerializer.DeserializeAsync<List<ImportedPost>>(stream, JsonSerializerOptions.Web, cancellationToken))!;

    Platformus.Content.Domain.Models.Class @class = await this.classCache.GetAsync(
      new ClassFilter { Code = new StringFilter { Equals = "Post" } }, cancellationToken
    ) ?? throw new InvalidOperationException("There is no class 'Post', import the data model first.");

    foreach (ImportedPost post in posts)
    {
      // The posts are matched by their URLs, so the import can be repeated.
      if (await this.objectService.GetObjectAtUrlAsync(post.Url, cancellationToken) != null)
        continue;

      Dictionary<string, JsonElement> values = new Dictionary<string, JsonElement> {
        ["url"] = JsonSerializer.SerializeToElement(post.Url),
        ["title"] = JsonSerializer.SerializeToElement(post.Title),
        ["content"] = JsonSerializer.SerializeToElement(post.Content)
      };

      if (post.Cover != null)
        values["cover"] = JsonSerializer.SerializeToElement(await this.UploadAsync(Path.Combine(Path.GetDirectoryName(path)!, post.Cover), cancellationToken));

      await this.objectService.CreateAsync(@class, values, ObjectService.AllCultures, isPublished: true, cancellationToken);
      this.logger.LogInformation("The post {Url} is imported.", post.Url);
    }
  }

  // Uploads the file to the "blog" folder of the file manager and returns its ID, the value of an image member.
  private async Task<string> UploadAsync(string path, CancellationToken cancellationToken)
  {
    Platformus.Core.Domain.Models.File? folder = await this.fileService.GetOrCreateFolderAsync("blog", cancellationToken);
    await using FileStream stream = File.OpenRead(path);
    Platformus.Core.Domain.Models.File file = await this.fileService.CreateAsync(
      new Platformus.Core.Domain.Models.File { Parent = folder, Name = Path.GetFileName(path) },
      stream,
      cancellationToken
    );

    return file.Id!;
  }
}
