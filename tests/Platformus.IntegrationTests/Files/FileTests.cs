// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Domain.Services.Signing;
using Platformus.IntegrationTests.Infrastructure;
using SixLabors.ImageSharp;

namespace Platformus.IntegrationTests.Files;

/// <summary>
/// The file manager, the delivery of the files, and the image processing.
/// </summary>
public class FileTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public FileTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Upload_SavesRecordAndContentWithTypeByExtension()
  {
    string folder = Unique("docs");
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new ByteArrayContent("Helmet, towel, toothbrush"u8.ToArray()) { Headers = { ContentType = new MediaTypeHeaderValue("image/png") } }, "content", "Packing List.TXT" },
      { new StringContent(folder), "folder" }
    };

    JsonNode file = await ApiClient.ReadJsonAsync(await (await this.AdminAsync()).SendAsync(HttpMethod.Post, "/api/v1/files", form), HttpStatusCode.Created);

    // The type sent by the client can't be trusted, so it's detected by the extension.
    string id = file["id"]!.GetValue<string>();

    Assert.Equal("text/plain", file["contentType"]!.GetValue<string>());
    Assert.Matches("^[a-z0-9]{8}$", id);
    Assert.Equal("packing-list.txt", file["name"]!.GetValue<string>());
    Assert.Equal($"/{folder}/packing-list.txt", await this.GetPathAsync(id));
    Assert.Equal($"{PlatformusFactory.FilesBaseUrl}/{id}/packing-list.txt", Url(file));
    Assert.Equal(25, file["size"]!.GetValue<long>());

    // The content is in the storage by its own path: the date, the ID, and the name it's uploaded with.
    string storageFilepath = await this.GetStorageFilepathAsync(id);

    Assert.Equal($"{DateTime.UtcNow:yyyy'/'MM'/'dd}/{id}-packing-list.txt", storageFilepath);
    Assert.Equal("Helmet, towel, toothbrush", await File.ReadAllTextAsync(Path.Combine(this.Factory.FilesPath, storageFilepath), TestContext.Current.CancellationToken));
    Assert.Equal("Helmet, towel, toothbrush", await (await this.Anonymous.GetAsync(Url(file))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Upload_TooLargeEmptyOrEscapingName_IsRejectedOrContained()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => settings["FileStorage:MaxFileSize"] = "1024");
    ApiClient admin = factory.CreateApiClient();
    string token = (await ApiClient.ReadJsonAsync(await admin.PostAsync("/api/v1/access-tokens", new { identifier = PlatformusFactory.AdminEmail, secret = PlatformusFactory.AdminPassword }), HttpStatusCode.OK))["id"]!.GetValue<string>();

    admin = admin.WithToken(token);

    HttpResponseMessage largeResponse = await admin.SendAsync(HttpMethod.Post, "/api/v1/files", new MultipartFormDataContent { { new ByteArrayContent(new byte[2048]), "content", "black-hole.bin" } });
    HttpResponseMessage emptyResponse = await admin.SendAsync(HttpMethod.Post, "/api/v1/files", new MultipartFormDataContent { { new ByteArrayContent([]), "content", "empty.txt" } });
    JsonNode escaping = await ApiClient.ReadJsonAsync(await admin.SendAsync(HttpMethod.Post, "/api/v1/files", new MultipartFormDataContent { { new ByteArrayContent("Take me to your leader"u8.ToArray()), "content", "../../evil.txt" } }), HttpStatusCode.Created);

    Assert.True(largeResponse.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge, ((int)largeResponse.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture));
    Assert.Equal(HttpStatusCode.BadRequest, emptyResponse.StatusCode);
    Assert.Equal("evil.txt", escaping["name"]!.GetValue<string>());
    Assert.Null(escaping["parent"]);
    Assert.False(File.Exists(Path.Combine(factory.RootPath, "evil.txt")));
    Assert.Equal(1, await factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().CountAsync(f => !f.IsFolder, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task UploadAndRename_NotAllowedExtension_IsRejected()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => {
      settings["FileStorage:FileExtensions:0"] = "txt";
      settings["FileStorage:FileExtensions:1"] = ".PDF";
    });
    ApiClient admin = factory.CreateApiClient();
    string token = (await ApiClient.ReadJsonAsync(await admin.PostAsync("/api/v1/access-tokens", new { identifier = PlatformusFactory.AdminEmail, secret = PlatformusFactory.AdminPassword }), HttpStatusCode.OK))["id"]!.GetValue<string>();

    admin = admin.WithToken(token);

    foreach (string filename in new[] { "trojan.exe", "photo.pdf.html", "txt" })
      Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(filename)).StatusCode);

    JsonNode file = await ApiClient.ReadJsonAsync(await UploadAsync("Horse.TXT"), HttpStatusCode.Created);
    string id = file["id"]!.GetValue<string>();

    Assert.Equal(HttpStatusCode.Created, (await UploadAsync("ticket.pdf")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/v1/files", new { id, name = "horse.exe" })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id, name = "wooden-horse.txt" })).StatusCode);

    // The folders have no extensions.
    Assert.Equal(HttpStatusCode.Created, (await admin.SendAsync(HttpMethod.Post, "/api/v1/files", new MultipartFormDataContent { { new StringContent("troy"), "name" } })).StatusCode);

    Task<HttpResponseMessage> UploadAsync(string filename) => admin.SendAsync(HttpMethod.Post, "/api/v1/files", new MultipartFormDataContent { { new ByteArrayContent("Beware of Greeks"u8.ToArray()), "content", filename } });
  }

  [Fact]
  public async Task Upload_SameNameInSameFolder_GetsNumber()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string folder = Unique("tickets");
    JsonNode first = await content.UploadFileAsync("boarding-pass.txt", "Seat 1A"u8.ToArray(), folder);
    JsonNode second = await content.UploadFileAsync("boarding-pass.txt", "Seat 2B"u8.ToArray(), folder);
    JsonNode third = await content.UploadFileAsync("boarding-pass.txt", "Seat 3C"u8.ToArray(), folder);

    Assert.Equal("boarding-pass.txt", first["name"]!.GetValue<string>());
    Assert.Equal("boarding-pass-1.txt", second["name"]!.GetValue<string>());
    Assert.Equal("boarding-pass-2.txt", third["name"]!.GetValue<string>());
    Assert.Equal("Seat 1A", await (await this.Anonymous.GetAsync(Url(first))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task RenameFolder_KeepsUrlsOfContent()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folderName = Unique("planets");
    JsonNode file = await content.UploadFileAsync("pluto.png", ContentBuilder.Png, folderName);
    string folderId = await this.GetFolderIdAsync($"/{folderName}");
    TestClass @class = await content.CreateClassAsync("Gallery");

    await content.AddMemberAsync(@class, "photo", "image");

    int objectId = await content.CreateObjectIdAsync(@class, new { photo = file["id"]!.GetValue<string>() });
    string newName = Unique("dwarf-planets");
    HttpResponseMessage response = await admin.PutAsync("/api/v1/files", new { id = folderId, name = newName });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal($"/{newName}/pluto.png", await this.GetPathAsync(file["id"]!.GetValue<string>()));
    Assert.Equal(Url(file), Url((await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["photo"]!));

    // The folders are only in the database, so the content of the file stays where it is.
    Assert.False(Directory.Exists(Path.Combine(this.Factory.FilesPath, folderName)));
    Assert.False(Directory.Exists(Path.Combine(this.Factory.FilesPath, newName)));
    Assert.True(File.Exists(Path.Combine(this.Factory.FilesPath, await this.GetStorageFilepathAsync(file["id"]!.GetValue<string>()))));
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(Url(file))).StatusCode);
  }

  // A file has one URL: by its ID and its current name, so a renamed file isn't delivered by the old name, and the name
  // is required. The names are unique in a folder.
  [Fact]
  public async Task RenameFile_ChangesUrl()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("logs");
    JsonNode file = await content.UploadFileAsync("day-1.txt", "Liftoff"u8.ToArray(), folder);
    string id = file["id"]!.GetValue<string>();

    await content.UploadFileAsync("day-2.txt", "Orbit"u8.ToArray(), folder);

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/v1/files", new { id, name = "day-2.txt" })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id, name = "first-day.txt" })).StatusCode);

    JsonNode renamedFile = await admin.GetJsonAsync($"/api/v1/files/{id}");

    Assert.Equal($"{PlatformusFactory.FilesBaseUrl}/{id}/first-day.txt", Url(renamedFile));
    Assert.Equal("Liftoff", await (await this.Anonymous.GetAsync(Url(renamedFile))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(Url(file))).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id}/FIRST-DAY.txt")).StatusCode);
  }

  // The concurrent uploads of the files with the same name into a new folder all succeed: the folder is created once,
  // and each file gets its own name, as a taken path is chosen again.
  [Fact]
  public async Task Upload_Concurrent_SameNameAndNewFolder()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = $"{Unique("launches")}/2026/12";
    JsonNode[] files = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => content.UploadFileAsync("countdown.txt", System.Text.Encoding.UTF8.GetBytes($"T-{i}"), folder)));

    Assert.Equal(8, files.Select(Url).Distinct().Count());

    foreach (JsonNode file in files)
      Assert.StartsWith($"/{folder}/countdown", await this.GetPathAsync(file["id"]!.GetValue<string>()));
  }

  // The concurrently saved objects move their temporary files into the same new subfolder (e.g. the first ones of a
  // month), it's created once, and the transactions of the objects go on.
  [Fact]
  public async Task TemporaryFile_ConcurrentObjects_ShareNewSubfolder()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("MissionPatch");
    string folder = Unique("patches");

    await content.AddMemberAsync(@class, "patch", "image", new { Subfolder = $"{folder}/{{yyyy}}" });

    JsonNode[] files = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => content.UploadFileAsync("patch.png", ContentBuilder.Png, isTemporary: true)));
    int[] objectIds = await Task.WhenAll(files.Select(f => content.CreateObjectIdAsync(@class, new { patch = f["id"]!.GetValue<string>() })));
    List<string> paths = [];

    foreach (int objectId in objectIds)
      paths.Add(await this.GetPathAsync((await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["patch"]!["id"]!.GetValue<string>()));

    Assert.Equal(6, paths.Distinct().Count());
    Assert.All(paths, p => Assert.StartsWith($"/{folder}/{DateTime.UtcNow.Year}/patch", p));
  }

  // A file that is being read (e.g. downloaded) is deleted too, its content is removed when it's closed (Windows
  // doesn't allow it by default, and the content would stay in the storage).
  [Fact]
  public async Task Delete_WhileRead_DeletesContent()
  {
    ApiClient admin = await this.AdminAsync();
    JsonNode file = await new ContentBuilder(admin).UploadFileAsync("telescope.txt", "Hubble"u8.ToArray(), Unique("reading"));
    string storageFilepath = await this.GetStorageFilepathAsync(file["id"]!.GetValue<string>());
    IFileStorage fileStorage = this.Factory.Services.GetRequiredService<IFileStorage>();

    await using (Stream stream = await fileStorage.CreateFileProxy(storageFilepath).ReadStreamAsync(TestContext.Current.CancellationToken))
      Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/files/{file["id"]}")).StatusCode);

    Assert.False(File.Exists(Path.Combine(this.Factory.FilesPath, storageFilepath)));
  }

  [Fact]
  public async Task Delete_UsedByObjectUsedByEntityOrNotEmptyFolder()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("gallery");
    string objectImageId = (await content.UploadFileAsync("saturn.png", ContentBuilder.Png, folder))["id"]!.GetValue<string>();
    string productImageId = (await content.UploadFileAsync("space-helmet.png", ContentBuilder.Png, folder))["id"]!.GetValue<string>();
    string objectImageStorageFilepath = await this.GetStorageFilepathAsync(objectImageId);
    string productImageStorageFilepath = await this.GetStorageFilepathAsync(productImageId);
    string folderId = await this.GetFolderIdAsync($"/{folder}");
    TestClass @class = await content.CreateClassAsync("Gallery");

    await content.AddMemberAsync(@class, "photo", "image");

    int objectId = await content.CreateObjectIdAsync(@class, new { photo = objectImageId });

    await admin.PostJsonAsync("/api/v1/products", new { name = "Space helmet", price = 1, imageId = productImageId });

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync($"/api/v1/files/{folderId}")).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/files/{objectImageId}")).StatusCode);
    Assert.Null((await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["photo"]);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.DeleteAsync($"/api/v1/files/{productImageId}")).StatusCode);
    Assert.False(File.Exists(Path.Combine(this.Factory.FilesPath, objectImageStorageFilepath)));
    Assert.True(File.Exists(Path.Combine(this.Factory.FilesPath, productImageStorageFilepath)));
  }

  // A temporary file is moved to the folder of the member (to its subfolder by the template) when the object is saved,
  // and it's public there, while the content stays where it is.
  [Fact]
  public async Task TemporaryFile_IsMovedToObjectFolderOnSave()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    JsonNode file = await content.UploadFileAsync("selfie-in-orbit.png", ContentBuilder.Png, isTemporary: true);
    TestClass @class = await content.CreateClassAsync("Gallery");
    string folder = Unique("gallery");

    await content.AddMemberAsync(@class, "photo", "image", new { Folder = await content.CreateFolderAsync(folder), Subfolder = "photos/{objectId}" });

    string id = file["id"]!.GetValue<string>();

    Assert.StartsWith("/.temp/", await this.GetPathAsync(id));
    Assert.True(file["isPrivate"]!.GetValue<bool>());

    string storageFilepath = await this.GetStorageFilepathAsync(id);
    int objectId = await content.CreateObjectIdAsync(@class, new { photo = id });
    JsonNode photo = (await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["photo"]!;

    Assert.Equal($"/{folder}/photos/{objectId}/selfie-in-orbit.png", await this.GetPathAsync(id));
    Assert.Equal($"{PlatformusFactory.FilesBaseUrl}/{id}/selfie-in-orbit.png", Url(photo));
    Assert.Equal(storageFilepath, await this.GetStorageFilepathAsync(id));
    Assert.False(await this.IsPrivateAsync(id));
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(Url(photo))).StatusCode);
  }

  // The subfolder is created on the top level if the folder isn't chosen.
  [Fact]
  public async Task TemporaryFile_WithoutFolder_IsMovedToSubfolderOnTopLevel()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Poster");
    string folder = Unique("posters");

    await content.AddMemberAsync(@class, "image", "image", new { Subfolder = $"{folder}/{{yyyy}}" });

    JsonNode file = await content.UploadFileAsync("launch.png", ContentBuilder.Png, isTemporary: true);
    await content.CreateObjectIdAsync(@class, new { image = file["id"]!.GetValue<string>() });

    Assert.Equal($"/{folder}/{DateTime.UtcNow.Year}/launch.png", await this.GetPathAsync(file["id"]!.GetValue<string>()));
  }

  // The object isn't saved if the folder of the member is deleted, so the files aren't moved to a wrong place.
  [Fact]
  public async Task TemporaryFile_FolderOfMemberIsDeleted_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Report");
    string folderId = await content.CreateFolderAsync(Unique("reports"));

    await content.AddMemberAsync(@class, "attachment", "file", new { Folder = folderId });
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/files/{folderId}")).StatusCode);

    JsonNode file = await content.UploadFileAsync("telemetry.txt", "All systems nominal"u8.ToArray(), isTemporary: true);

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(@class.Url, new { attachment = file["id"]!.GetValue<string>() })).StatusCode);
    Assert.Empty((await admin.GetJsonAsync($"{@class.Url}?isPublished.equals=false")).AsArray());
    Assert.StartsWith("/.temp/", await this.GetPathAsync(file["id"]!.GetValue<string>()));
  }

  // The files can't be moved to the temporary folder (e.g. it's chosen for a member by the API), as they'd be deleted.
  [Fact]
  public async Task TemporaryFile_FolderOfMemberIsTemporary_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Ticket");
    JsonNode file = await content.UploadFileAsync("boarding-pass.txt", "Gate 42"u8.ToArray(), isTemporary: true);

    await content.AddMemberAsync(@class, "pass", "file", new { Folder = await this.GetFolderIdAsync("/.temp") });
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(@class.Url, new { pass = file["id"]!.GetValue<string>() })).StatusCode);
  }

  // There are no folders in the temporary folder, so only its direct content is temporary.
  [Fact]
  public async Task TemporaryFolder_CantHaveFolders()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);

    await content.UploadFileAsync("checklist.txt", "Fuel, oxygen"u8.ToArray(), isTemporary: true);

    Assert.Equal(HttpStatusCode.Created, (await this.CreateFolderAsync(admin, await content.CreateFolderAsync(Unique("hangars")))).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.CreateFolderAsync(admin, await this.GetFolderIdAsync("/.temp"))).StatusCode);
  }

  // The folder of the temporary files stays private and on its place, so the files of the visitors don't become public,
  // and the cleanup finds them.
  [Fact]
  public async Task TemporaryFolder_CantBeChanged()
  {
    ApiClient admin = await this.AdminAsync();

    await new ContentBuilder(admin).UploadFileAsync("visa.txt", "Mars, 2031"u8.ToArray(), isTemporary: true);

    string id = await this.GetFolderIdAsync("/.temp");

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/v1/files", new { id, name = "temp", isPrivate = true })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync("/api/v1/files", new { id, name = ".temp", isPrivate = false })).StatusCode);
    Assert.True(await this.IsPrivateAsync(id));
  }

  // The image parameters of a file that can't be resized (e.g. an animated GIF or an SVG preview of the admin panel)
  // are ignored, so it isn't processed (or tried to be processed on each request).
  [Fact]
  public async Task Get_NotResizableFileWithImageParameters_IsDeliveredAsItIs()
  {
    using MemoryStream gif = new MemoryStream();

    using (Image<SixLabors.ImageSharp.PixelFormats.Rgba32> image = new Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(2, 1))
      await image.SaveAsGifAsync(gif, TestContext.Current.CancellationToken);

    JsonNode file = await new ContentBuilder(await this.AdminAsync()).UploadFileAsync("spinner.gif", gif.ToArray(), Unique("spinners"));
    HttpResponseMessage response = await this.Anonymous.GetAsync($"{Url(file)}?w=64&h=64");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Equal(gif.ToArray(), await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    Assert.False(Directory.Exists(Path.Combine(this.Factory.FilesPath, ".cache", await this.GetStorageFilepathAsync(file["id"]!.GetValue<string>()))));
  }

  // The storage is read only once, so the lost content (e.g. the storage is restored from an older backup) is found
  // only by reading it.
  [Fact]
  public async Task Get_LostContent_Returns404()
  {
    ApiClient admin = await this.AdminAsync();
    JsonNode file = await new ContentBuilder(admin).UploadFileAsync("nebula.png", ContentBuilder.Png, Unique("lost"));
    string id = file["id"]!.GetValue<string>();

    File.Delete(Path.Combine(this.Factory.FilesPath, await this.GetStorageFilepathAsync(id)));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(Url(file))).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{Url(file)}?w=1&s={this.SignImage(id, 1, null)}")).StatusCode);
  }

  // The cleanup deletes the abandoned temporary files and the content without the records in the old date directories,
  // but not the temporary files that are still fresh and the content of the files.
  [Fact]
  public async Task Cleanup_DeletesAbandonedFiles()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    JsonNode abandonedFile = await content.UploadFileAsync("draft.txt", "Abandoned"u8.ToArray(), isTemporary: true);
    JsonNode freshFile = await content.UploadFileAsync("draft.txt", "Fresh"u8.ToArray(), isTemporary: true);
    JsonNode oldFile = await content.UploadFileAsync("archive.txt", "Old"u8.ToArray(), Unique("archive"));
    string abandonedFileId = abandonedFile["id"]!.GetValue<string>();
    string oldFileId = oldFile["id"]!.GetValue<string>();
    string abandonedStorageFilepath = await this.GetStorageFilepathAsync(abandonedFileId);
    string directoryPath = StoragePaths.GetDirectoryPath(DateTime.UtcNow.AddDays(-3));
    string oldStorageFilepath = $"{directoryPath}/{oldFileId}-archive.txt";
    string orphanPath = Path.Combine(this.Factory.FilesPath, directoryPath, $"{Unique("orphan")}-upload.txt");

    // The old file is uploaded days ago, and the content of a failed upload is left near it.
    Directory.CreateDirectory(Path.Combine(this.Factory.FilesPath, directoryPath));
    File.Move(Path.Combine(this.Factory.FilesPath, await this.GetStorageFilepathAsync(oldFileId)), Path.Combine(this.Factory.FilesPath, oldStorageFilepath));
    await File.WriteAllTextAsync(orphanPath, "Failed", TestContext.Current.CancellationToken);
    await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.Id == oldFileId).ExecuteUpdateAsync(s => s.SetProperty(f => f.StorageFilepath, oldStorageFilepath), TestContext.Current.CancellationToken));
    await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.Id == abandonedFileId).ExecuteUpdateAsync(s => s.SetProperty(f => f.Created, DateTime.UtcNow.AddDays(-2)), TestContext.Current.CancellationToken));
    await this.Factory.Services.GetRequiredService<FileCleanupService>().CleanUpAsync(TestContext.Current.CancellationToken);

    Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/v1/files/{abandonedFileId}")).StatusCode);
    Assert.False(File.Exists(Path.Combine(this.Factory.FilesPath, abandonedStorageFilepath)));
    Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/files/{freshFile["id"]}")).StatusCode);
    Assert.False(File.Exists(orphanPath));
    Assert.Equal("Old", await (await this.Anonymous.GetAsync(Url(oldFile))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Theory]
  [InlineData("/files/%2e%2e/platformus.db")]
  [InlineData("/files/..%2fplatformus.db")]
  [InlineData("/files/a/%2e%2e/%2e%2e/platformus.db")]
  [InlineData("/files/..%5cplatformus.db")]
  [InlineData("/files/no-such-file.txt")]
  [InlineData("/files/abcd1234/no-such-file.txt")]
  [InlineData("/files/abcd1234/..%2f..%2fplatformus.db")]
  [InlineData("/files/ABCD1234/file.txt")]
  [InlineData("/files/.cache")]
  public async Task Get_PathOutsideStorageOrMissing_Returns404(string url)
  {
    HttpResponseMessage response = await this.Anonymous.GetAsync(url);

    Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest, $"{url}: {(int)response.StatusCode}");
  }

  [Theory]
  [InlineData("page.html", "<script>alert(1)</script>")]
  [InlineData("image.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>")]
  [InlineData("script.js", "alert(1)")]
  public async Task Get_ActiveContent_IsDownloadedAndSandboxed(string name, string body)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    JsonNode file = await content.UploadFileAsync(name, System.Text.Encoding.UTF8.GetBytes(body), Unique("active"));
    HttpResponseMessage response = await this.Anonymous.GetAsync(Url(file));

    Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
    Assert.Contains("sandbox", response.Headers.GetValues("Content-Security-Policy").Single());
    Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
  }

  // A PDF is shown by the browser (its PDF viewer doesn't work in the sandbox), so it has no content security policy.
  [Fact]
  public async Task Get_Pdf_IsShownWithoutSandbox()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    JsonNode file = await content.UploadFileAsync("flight-manual.pdf", "%PDF-1.4"u8.ToArray(), Unique("manuals"));
    HttpResponseMessage response = await this.Anonymous.GetAsync(Url(file));

    Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
    Assert.Null(response.Content.Headers.ContentDisposition);
    Assert.False(response.Headers.Contains("Content-Security-Policy"));
    Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
  }

  // A public file is cached for long, as its URL always means the same content (another file gets another ID, and a
  // renamed one gets another URL), and a private file is never kept by the shared caches.
  [Fact]
  public async Task Get_CachesPublicFileForLong()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("banners");
    JsonNode file = await content.UploadFileAsync("banner.txt", "Launch"u8.ToArray(), folder);
    JsonNode privateFile = await content.UploadFileAsync("plan.txt", "Secret"u8.ToArray(), Unique("plans"), isPrivate: true);
    HttpResponseMessage response = await this.Anonymous.GetAsync(Url(file));

    Assert.Equal("public, max-age=31536000, immutable", response.Headers.CacheControl!.ToString());
    Assert.Equal($"\"{file["id"]}\"", response.Headers.ETag!.ToString());
    Assert.Equal("public, max-age=31536000, immutable", (await this.Anonymous.GetAsync($"{Url(file)}?w=480")).Headers.CacheControl!.ToString());

    CacheControlHeaderValue privateCacheControl = (await this.Anonymous.GetAsync(Url(privateFile))).Headers.CacheControl!;

    Assert.True(privateCacheControl.Private && privateCacheControl.NoCache && privateCacheControl.MaxAge == null);

    // The file is replaced by another one with the same name, it has another URL.
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/files/{file["id"]}")).StatusCode);

    JsonNode newFile = await content.UploadFileAsync("banner.txt", "Landing"u8.ToArray(), folder);

    Assert.Equal("banner.txt", newFile["name"]!.GetValue<string>());
    Assert.NotEqual(Url(file), Url(newFile));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(Url(file))).StatusCode);
    Assert.Equal("Landing", await (await this.Anonymous.GetAsync(Url(newFile))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Get_ConditionalAndRangeRequests()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    JsonNode file = await content.UploadFileAsync("countdown.txt", "9876543210"u8.ToArray(), Unique("range"));
    string url = Url(file);
    HttpResponseMessage response = await this.Anonymous.GetAsync(url);
    string etag = response.Headers.ETag!.ToString();
    HttpResponseMessage notModified = await this.Anonymous.GetAsync(url, new Dictionary<string, string> { ["If-None-Match"] = etag });
    HttpResponseMessage partial = await this.Anonymous.GetAsync(url, new Dictionary<string, string> { ["Range"] = "bytes=2-5" });

    Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
    Assert.Equal(HttpStatusCode.PartialContent, partial.StatusCode);
    Assert.Equal("7654", await partial.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  [Fact]
  public async Task Get_ResizedImage_IsProcessedAndCached()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string folder = Unique("img");
    JsonNode file = await content.UploadFileAsync("milky-way.png", ContentBuilder.Png, folder);
    string id = file["id"]!.GetValue<string>();
    string url = Url(file);
    string cachePath = Path.Combine(this.Factory.FilesPath, ".cache", await this.GetStorageFilepathAsync(id));

    string widthSignature = this.SignImage(id, 1, null);

    using (Image image = Image.Load(await (await this.Anonymous.GetAsync($"{url}?w=1&s={widthSignature}")).Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)))
      Assert.Equal(1, image.Width);

    // The fit doesn't matter if only one size is set, so it's the same cached image (and signature); another size is
    // another one.
    await this.Anonymous.GetAsync($"{url}?w=1&fit=contain&s={widthSignature}");
    await this.Anonymous.GetAsync($"{url}?h=1&s={this.SignImage(id, null, 1)}");

    Assert.Equal(2, Directory.GetFiles(cachePath).Length);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?w=1&s={widthSignature}")).StatusCode);
  }

  [Theory]
  [InlineData("w=0")]
  [InlineData("w=-1")]
  [InlineData("w=4001")]
  [InlineData("w=1.5")]
  [InlineData("w=1&w=2")]
  [InlineData("fit=stretch&w=1&h=1")]
  [InlineData("crop=1,2,3")]
  [InlineData("crop=0,0,0,1")]
  [InlineData("w=300")]
  [InlineData("w=512&h=512")]
  [InlineData("crop=0,0,1,1")]
  [InlineData("w=300&s=AAAAAAAAAAAAAAAAAAAAAA")]
  public async Task Get_InvalidImageParameters_Returns400(string query)
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    JsonNode file = await content.UploadFileAsync("mars.png", ContentBuilder.Png, Unique("bad"));

    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.GetAsync($"{Url(file)}?{query}")).StatusCode);
  }

  // Only the preset sizes (of the app and of the admin panel) are processed without the signature of the server, any
  // other size or crop needs it, and a signature is valid only for its file and processing.
  [Fact]
  public async Task Get_ProcessedImage_IsPresetOrSigned()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    string folder = Unique("signed");
    JsonNode file = await content.UploadFileAsync("nebula.png", ContentBuilder.Png, folder);
    JsonNode otherFile = await content.UploadFileAsync("quasar.png", ContentBuilder.Png, folder);
    string id = file["id"]!.GetValue<string>();
    string url = Url(file);

    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?w=960")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?w=64&h=64")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?w=512&h=512&fit=contain")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?w=300&h=200&s={this.SignImage(id, 300, 200)}")).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{url}?crop=0,0,1,1&s={this.SignImage(id, null, null, crop: "0,0,1,1")}")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.GetAsync($"{url}?w=300&h=200&fit=contain&s={this.SignImage(id, 300, 200)}")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.GetAsync($"{Url(otherFile)}?w=300&h=200&s={this.SignImage(id, 300, 200)}")).StatusCode);

    // The signed crop is still checked against the image.
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.GetAsync($"{url}?crop=5,5,10,10&s={this.SignImage(id, null, null, crop: "5,5,10,10")}")).StatusCode);
  }

  // The private files (and the temporary ones) are delivered only with the tokens the API issues in their URLs, without
  // a valid token they don't exist for the client (even as the processed images). Any file is delivered only by exactly
  // its ID and name.
  [Fact]
  public async Task Get_PrivateFile_IsDeliveredOnlyWithToken()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("crew");
    JsonNode file = await content.UploadFileAsync("medical-report.png", ContentBuilder.Png, folder, isPrivate: true);
    JsonNode otherFile = await content.UploadFileAsync("flight-plan.txt", "To the Moon"u8.ToArray(), folder, isPrivate: true);
    JsonNode publicFile = await content.UploadFileAsync("mission-patch.png", ContentBuilder.Png, folder);
    string url = WithoutToken(Url(file));
    string token = GetToken(Url(file));
    string id = file["id"]!.GetValue<string>();
    JsonNode temporaryFile = await content.UploadFileAsync("selfie.png", ContentBuilder.Png, isTemporary: true);

    HttpResponseMessage response = await this.Anonymous.GetAsync(Url(file));

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
    Assert.Equal("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync($"{Url(file)}&w=480")).StatusCode);
    Assert.True(temporaryFile["isPrivate"]!.GetValue<bool>());
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(Url(temporaryFile))).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{url}?w=480")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{url}?token=1.{token[(token.IndexOf('.') + 1)..]}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{WithoutToken(Url(otherFile))}?token={token}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id}/MEDICAL-REPORT.png?token={token}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id}/medica~1.png?token={token}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id}/medical-report.png::$DATA?token={token}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{id.ToUpperInvariant()}/medical-report.png?token={token}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(WithoutToken(Url(temporaryFile)))).StatusCode);
    Assert.DoesNotContain("token", Url(publicFile));
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(Url(publicFile))).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"/files/{publicFile["id"]}/MISSION-PATCH.png")).StatusCode);
  }

  [Fact]
  public async Task Get_PrivateFileWithExpiredToken_Returns404()
  {
    ContentBuilder content = new ContentBuilder(await this.AdminAsync());
    JsonNode file = await content.UploadFileAsync("launch-codes.txt", "3-2-1"u8.ToArray(), Unique("vault"), isPrivate: true);
    FileTokenService pastFileTokenService = new FileTokenService(
      Options.Create(new FileStorageOptions()),
      new Signer(Options.Create(new AccessTokenGeneratorOptions { ServerKey = PlatformusFactory.ServerKey }), new PastTimeProvider(TimeSpan.FromHours(2)))
    );

    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{WithoutToken(Url(file))}?token={pastFileTokenService.CreateToken(file["id"]!.GetValue<string>())}")).StatusCode);
  }

  // A file becomes private or public at once, by the same URL (only with the token when it's private).
  [Fact]
  public async Task Edit_ChangesPrivacyAtOnce()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    JsonNode file = await content.UploadFileAsync("star-map.png", ContentBuilder.Png, Unique("archive"));
    string fileId = file["id"]!.GetValue<string>();
    string url = Url(file);

    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(url)).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id = fileId, name = "star-map.png", isPrivate = true })).StatusCode);

    JsonNode privateFile = await admin.GetJsonAsync($"/api/v1/files/{fileId}");

    Assert.Equal(url, WithoutToken(Url(privateFile)));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(url)).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(Url(privateFile))).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id = fileId, name = "star-map.png", isPrivate = false })).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.GetAsync(url)).StatusCode);
  }

  // A folder that becomes private makes all its content private once, and the new files and folders are private there
  // by default, but each of them can be made public. A folder that becomes public doesn't make its content public.
  [Fact]
  public async Task PrivateFolder_MakesItsContentPrivate()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("crew");
    JsonNode file = await content.UploadFileAsync("roster.txt", "Kirk, Spock"u8.ToArray(), $"{folder}/bridge");
    string fileId = file["id"]!.GetValue<string>();
    string folderId = await this.GetFolderIdAsync($"/{folder}");
    string subfolderId = await this.GetFolderIdAsync($"/{folder}/bridge");

    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id = folderId, name = folder, isPrivate = true })).StatusCode);
    Assert.True(await this.IsPrivateAsync(subfolderId));
    Assert.True(await this.IsPrivateAsync(fileId));
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(Url(file))).StatusCode);

    JsonNode newFile = await content.UploadFileAsync("logbook.txt", "Stardate 41153.7"u8.ToArray(), $"{folder}/bridge");
    string newFileId = newFile["id"]!.GetValue<string>();

    Assert.True(newFile["isPrivate"]!.GetValue<bool>());
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id = newFileId, name = "logbook.txt", isPrivate = false })).StatusCode);
    Assert.False(await this.IsPrivateAsync(newFileId));
    Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync("/api/v1/files", new { id = folderId, name = folder, isPrivate = false })).StatusCode);
    Assert.False(await this.IsPrivateAsync(folderId));
    Assert.True(await this.IsPrivateAsync(subfolderId));
    Assert.True(await this.IsPrivateAsync(fileId));
  }

  // A token is valid only for the file it's issued for, even if another file has its name later.
  [Fact]
  public async Task Get_TokenOfDeletedFile_IsNotValidForNewOneWithSameName()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    string folder = Unique("hangar");
    JsonNode file = await content.UploadFileAsync("blueprint.txt", "Version 1"u8.ToArray(), folder, isPrivate: true);

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/files/{file["id"]}")).StatusCode);

    JsonNode newFile = await content.UploadFileAsync("blueprint.txt", "Version 2"u8.ToArray(), folder, isPrivate: true);

    Assert.Equal("blueprint.txt", newFile["name"]!.GetValue<string>());
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync($"{WithoutToken(Url(newFile))}?token={GetToken(Url(file))}")).StatusCode);
    Assert.Equal("Version 2", await (await this.Anonymous.GetAsync(Url(newFile))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
  }

  // The files uploaded to a member with a private folder are private, and only the users who can view the files get the
  // URLs with the tokens of them (the others get only their IDs, e.g. by the public API of the class). A file chosen
  // from the file manager stays where it is and keeps its privacy, as it can be used elsewhere.
  [Fact]
  public async Task PrivateMember_UploadedFilesArePrivateWithTokensForFileViewersOnly()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Applicant");

    string folder = Unique("applicants");

    await content.AddMemberAsync(@class, "cv", "file", new { Folder = await content.CreateFolderAsync(folder, isPrivate: true), Subfolder = "{objectId}" });
    await content.EnableApiMethodAsync(@class, "GET");

    JsonNode file = await content.UploadFileAsync("cv.txt", "Experienced pilot"u8.ToArray(), isTemporary: true);
    string fileId = file["id"]!.GetValue<string>();
    int objectId = await content.CreateObjectIdAsync(@class, new { cv = fileId, isPublished = true });
    JsonNode publicFile = await content.UploadFileAsync("brochure.txt", "Join us"u8.ToArray(), Unique("brochures"));
    int otherObjectId = await content.CreateObjectIdAsync(@class, new { cv = publicFile["id"]!.GetValue<string>(), isPublished = true });
    TestUser editor = await this.CreateUserAsync("Content.View");
    JsonNode anonymousCv = (await this.Anonymous.GetJsonAsync($"{@class.Url}/{objectId}"))["cv"]!;
    JsonNode editorCv = (await editor.Client.GetJsonAsync($"{@class.Url}/{objectId}"))["cv"]!;
    JsonNode adminCv = (await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["cv"]!;
    string idOnly = $"{{\"id\":\"{fileId}\"}}";

    Assert.Equal($"/{folder}/{objectId}/cv.txt", await this.GetPathAsync(fileId));
    Assert.True(adminCv["isPrivate"]!.GetValue<bool>());

    // The ones who can't view the files get only the ID of a private file, not even its name.
    Assert.Equal(idOnly, anonymousCv.ToJsonString());
    Assert.Equal(idOnly, editorCv.ToJsonString());
    Assert.Equal(HttpStatusCode.NotFound, (await this.Anonymous.GetAsync(WithoutToken(Url(adminCv)))).StatusCode);
    Assert.Equal("Experienced pilot", await (await this.Anonymous.GetAsync(Url(adminCv))).Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    Assert.False((await this.Anonymous.GetJsonAsync($"{@class.Url}/{otherObjectId}"))["cv"]!["isPrivate"]!.GetValue<bool>());

    // The response with a token isn't cached, so the next one has a token too, and the anonymous one doesn't get it.
    Assert.Contains("?token=", Url((await admin.GetJsonAsync($"{@class.Url}/{objectId}"))["cv"]!));
    Assert.Equal(idOnly, (await this.Anonymous.GetJsonAsync($"{@class.Url}/{objectId}"))["cv"]!.ToJsonString());
  }

  // The visitors (by the public API) can't take the files by their IDs (e.g. a temporary one an editor has just
  // uploaded, it would be moved to the folder of their object), they only keep the files of the objects.
  [Fact]
  public async Task PublicApi_CantChangeFiles()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Postcard");

    await content.AddMemberAsync(@class, "photo", "file");
    await content.EnableApiMethodAsync(@class, "POST");
    await content.EnableApiMethodAsync(@class, "PUT");

    string temporaryFileId = (await content.UploadFileAsync("passport.png", ContentBuilder.Png, isTemporary: true))["id"]!.GetValue<string>();
    string fileId = (await content.UploadFileAsync("earthrise.png", ContentBuilder.Png, isTemporary: true))["id"]!.GetValue<string>();
    int objectId = await content.CreateObjectIdAsync(@class, new { photo = fileId, isPublished = true });

    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync(@class.Url, new { photo = temporaryFileId })).StatusCode);
    Assert.StartsWith("/.temp/", await this.GetPathAsync(temporaryFileId));
    Assert.Equal(HttpStatusCode.NoContent, (await this.Anonymous.PutAsync(@class.Url, new { id = objectId, photo = fileId })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PutAsync(@class.Url, new { id = objectId })).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PatchAsync($"{@class.Url}/{objectId}", new[] { new { op = "replace", path = "/photo", value = temporaryFileId } })).StatusCode);
  }

  // The content managers choose the files of the objects only with the permissions of the files, otherwise they keep
  // the files the objects have.
  [Fact]
  public async Task ContentManager_ChangesFilesOnlyWithFilePermissions()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Badge");

    await content.AddMemberAsync(@class, "icon", "image");
    await content.AddMemberAsync(@class, "title", "singleLinePlainText");

    string fileId = (await content.UploadFileAsync("comet.png", ContentBuilder.Png, Unique("badges")))["id"]!.GetValue<string>();
    int objectId = await content.CreateObjectIdAsync(@class, new { icon = fileId });
    ApiClient editor = (await this.CreateUserAsync("Content.Manage")).Client;
    ApiClient fileEditor = (await this.CreateUserAsync("Content.Manage", "Files.View")).Client;

    Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync(@class.Url, new { icon = fileId })).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await editor.PatchAsync($"{@class.Url}/{objectId}", new[] { new { op = "replace", path = "/title", value = "Comet" } })).StatusCode);
    Assert.Equal(HttpStatusCode.Created, (await fileEditor.PostAsync(@class.Url, new { icon = fileId })).StatusCode);
  }

  // The URL of a file in the API response.
  private static string Url(JsonNode? file)
  {
    return file!["url"]!.GetValue<string>();
  }

  // The URL of a private file without its token.
  private static string WithoutToken(string url)
  {
    return url.Split('?')[0];
  }

  // The token in the URL of a private file.
  private static string GetToken(string url)
  {
    return Uri.UnescapeDataString(url[(url.IndexOf("?token=", StringComparison.Ordinal) + "?token=".Length)..]);
  }

  private string SignImage(string fileId, int? width, int? height, bool isContained = false, string? crop = null)
  {
    return this.Factory.Services.GetRequiredService<ImageUrlSigner>().Sign(fileId, width, height, isContained, crop)!;
  }

  // Creates a folder in the parent folder.
  private Task<HttpResponseMessage> CreateFolderAsync(ApiClient admin, string parentId)
  {
    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent(Unique("hangar")), "name" },
      { new StringContent(parentId), "parent.id" }
    };

    return admin.SendAsync(HttpMethod.Post, "/api/v1/files", form);
  }

  private Task<string> GetStorageFilepathAsync(string id)
  {
    return this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.Id == id).Select(f => f.StorageFilepath!).FirstAsync(TestContext.Current.CancellationToken));
  }

  // The path of a file or a folder in the file manager by the names of the folders above it (e.g. "/crew/roster.txt").
  private async Task<string> GetPathAsync(string id)
  {
    string path = string.Empty;

    for (string? currentId = id; currentId != null;)
    {
      var file = await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.Id == currentId).Select(f => new { f.Name, f.ParentId }).FirstAsync(TestContext.Current.CancellationToken));

      path = $"/{file.Name}{path}";
      currentId = file.ParentId;
    }

    return path;
  }

  // The ID of a folder by its path in the file manager (e.g. "/crew/bridge").
  private async Task<string> GetFolderIdAsync(string path)
  {
    string? id = null;

    foreach (string name in path.Trim('/').Split('/'))
    {
      string? parentId = id;

      id = await this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.ParentId == parentId && f.Name == name).Select(f => f.Id).FirstAsync(TestContext.Current.CancellationToken));
    }

    return id!;
  }

  private Task<bool> IsPrivateAsync(string id)
  {
    return this.Factory.WithDbAsync(db => db.Set<Core.Data.Entities.File>().Where(f => f.Id == id).Select(f => f.IsPrivate).FirstAsync(TestContext.Current.CancellationToken));
  }

  // The time in the past, so the tokens are issued expired.
  private sealed class PastTimeProvider : TimeProvider
  {
    private readonly TimeSpan offset;

    public PastTimeProvider(TimeSpan offset)
    {
      this.offset = offset;
    }

    public override DateTimeOffset GetUtcNow()
    {
      return base.GetUtcNow() - this.offset;
    }
  }
}
