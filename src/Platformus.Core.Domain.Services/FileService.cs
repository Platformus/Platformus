// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Data.Common;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.Events;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Filters;
using Platformus.Core.Shared;
using File = Platformus.Core.Domain.Models.File;

namespace Platformus.Core.Domain.Services;

/// <inheritdoc cref="IFileService"/>
public class FileService : EventPublishingService<string, Data.Entities.File, File, FileFilter>, IFileService
{
  private const string NameTakenMessage = "There is a file or folder with this name here already.";

  // The folder of the temporary files must stay private and on its place (otherwise the files uploaded by the visitors
  // could become public, or the cleanup would lose them).
  private const string TempFolderChangedMessage = "The folder of the temporary files can't be changed or deleted.";
  private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new FileExtensionContentTypeProvider();

  private readonly IFileStorage fileStorage;
  private readonly FileStorageOptions options;
  private readonly TimeProvider timeProvider;
  private readonly ILogger<FileService> logger;

  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<File>>? EventInclusions => [new InclusionBuilder<File>().Add(f => f.LocalizedFiles).Build()];

  private DbSet<Data.Entities.File> Files => this.dbContext.Set<Data.Entities.File>();

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FileService(DbContext dbContext, IEventPublisher eventPublisher, IFileStorage fileStorage, IOptions<FileStorageOptions> options, TimeProvider timeProvider, IEnumerable<IQueryPrefilter<Data.Entities.File, FileFilter>>? queryPrefilters = null, IValidator<File>? validator = null, ILogger<FileService>? logger = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
    this.fileStorage = fileStorage;
    this.options = options.Value;
    this.timeProvider = timeProvider;
    this.logger = logger ?? NullLogger<FileService>.Instance;
  }

  /// <inheritdoc/>
  public async Task<File> CreateAsync(File file, Stream? content, CancellationToken cancellationToken = default)
  {
    File? parent = await this.GetFolderAsync(file.Parent?.Id, cancellationToken);

    if (content == null)
    {
      string folderName = NormalizeName(file.Name);

      if (IsTempFolder(parent))
        throw Invalid("The folders can't be created in the folder of the temporary files.");

      if (await this.IsNameTakenAsync(parent?.Id, folderName, null, cancellationToken))
        throw Invalid(NameTakenMessage);

      return await this.CreateRecordAsync(new File { Parent = parent, IsFolder = true, Name = folderName, IsPrivate = file.IsPrivate || parent?.IsPrivate == true }, cancellationToken);
    }

    string filename = FilenameNormalizer.Normalize(file.Name);

    if (filename.Length == 0)
      filename = "file";

    this.CheckExtension(filename);

    if (!content.CanSeek)
      throw new ArgumentException("The content must be a seekable stream, as its size is taken from it.", nameof(content));

    // The IDs are random and long enough, so a taken one is almost impossible (the primary key would reject it anyway).
    string id = FileIds.Create();
    long size = content.Length - content.Position;
    string storageFilepath = StoragePaths.CreateFilepath(id, filename, this.timeProvider.GetUtcNow().UtcDateTime);

    try
    {
      await this.fileStorage.CreateFileProxy(storageFilepath).WriteStreamAsync(content, cancellationToken);

      return await this.CreateRecordAsync(
        new File {
          Id = id,
          Parent = parent,
          Name = await this.GetFreeNameAsync(parent?.Id, filename, cancellationToken),
          // The type is detected by the extension (the one sent by the browser can't be trusted).
          ContentType = ContentTypeProvider.TryGetContentType(filename, out string? contentType) ? contentType : "application/octet-stream",
          Size = size,
          StorageFilepath = storageFilepath,
          IsPrivate = file.IsPrivate || parent?.IsPrivate == true
        },
        cancellationToken
      );
    }

    // A partly written file, or a file without a record (e.g. the request is aborted), isn't left in the storage.
    catch
    {
      await this.DeleteQuietlyAsync(storageFilepath);
      throw;
    }
  }

  /// <inheritdoc/>
  public override Task<File> CreateAsync(File file, CancellationToken cancellationToken = default)
  {
    return this.CreateAsync(file, null, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Renames a file or folder (the name must be free in its folder), changes whether it's private, and replaces the
  /// alternative texts of a file if they are set. A folder that becomes private makes all its content private.
  /// </remarks>
  public override async Task EditAsync(File file, CancellationToken cancellationToken = default)
  {
    File storedFile = await this.GetByIdAsync(file.Id, cancellationToken: cancellationToken) ?? throw Invalid("There is no such file or folder.");

    if (IsTempFolder(storedFile))
      throw Invalid(TempFolderChangedMessage);

    string name = NormalizeName(file.Name);
    bool isRenamed = name != storedFile.Name;
    bool becomesPrivate = file.IsPrivate && !storedFile.IsPrivate;
    bool isChanged = isRenamed || file.IsPrivate != storedFile.IsPrivate;
    List<Data.Entities.LocalizedFile>? localizedFiles = storedFile.IsFolder ? null : file.LocalizedFiles?
      .Where(lf => !string.IsNullOrWhiteSpace(lf.Alt))
      .Select(lf => new Data.Entities.LocalizedFile { FileId = storedFile.Id, CultureId = lf.Culture!.Id, Alt = lf.Alt!.Trim() })
      .ToList();

    if (!isChanged && localizedFiles == null) return;

    // The extension of a file that is uploaded already can stay, even if it isn't allowed anymore.
    if (!storedFile.IsFolder && !string.Equals(Path.GetExtension(name), Path.GetExtension(storedFile.Name), StringComparison.OrdinalIgnoreCase))
      this.CheckExtension(name);

    if (isRenamed && await this.IsNameTakenAsync(storedFile.Parent?.Id, name, storedFile.Id, cancellationToken))
      throw Invalid(NameTakenMessage);

    await this.dbContext.InTransactionAsync(async () => {
      if (isChanged)
      {
        storedFile.Name = name;
        storedFile.IsPrivate = file.IsPrivate;
        await base.EditAsync(storedFile, cancellationToken);
      }

      // The content of the folder is changed without the events.
      if (storedFile.IsFolder && becomesPrivate)
        await this.MakeContentPrivateAsync(storedFile.Id, cancellationToken);

      if (localizedFiles != null)
        await this.dbContext.ReplaceAsync(lf => lf.FileId == storedFile.Id, localizedFiles, cancellationToken);
    }, cancellationToken);

    // A changed file or folder is saved by the base method, which publishes the event, the alternative texts only are
    // saved without it.
    if (!isChanged)
      await this.PublishAsync(ModelEventAction.Edited, storedFile.Id);
  }

  /// <inheritdoc/>
  public async Task<File?> MoveAsync(string id, string? folderId, string subfolderPath, CancellationToken cancellationToken = default)
  {
    File? file = await this.GetByIdAsync(id, [new InclusionBuilder<File>().Add(f => f.Parent).Build()], cancellationToken);

    if (file == null)
      return null;

    if (file.IsFolder)
      throw Invalid("Only the files can be moved for now.");

    File? folder = await this.GetOrCreateFolderAsync(await this.GetFolderAsync(folderId, cancellationToken), subfolderPath, cancellationToken);

    // The temporary files are deleted by the cleanup, so the other files can't be moved there.
    if (IsTempFolder(folder))
      throw Invalid("The files can't be moved to the folder of the temporary files.");

    if (folder?.Id == file.Parent?.Id)
      return file;

    // A temporary file is private only till its folder is known, so it gets the privacy of the folder.
    file.IsPrivate = (file.IsPrivate && !IsTempFolder(file.Parent)) || folder?.IsPrivate == true;
    file.Name = await this.GetFreeNameAsync(folder?.Id, file.Name!, cancellationToken);
    file.Parent = folder;
    await base.EditAsync(file, cancellationToken);
    return file;
  }

  /// <inheritdoc/>
  public Task<File?> GetOrCreateFolderAsync(string folderPath, CancellationToken cancellationToken = default)
  {
    return this.GetOrCreateFolderAsync(null, folderPath, cancellationToken);
  }

  /// <inheritdoc/>
  public async Task<File> GetOrCreateTempFolderAsync(CancellationToken cancellationToken = default)
  {
    // The name starts with a dot, so it's created directly (the normalized names can't start with it).
    return await this.GetOrCreateFolderAsync(null, IFileService.TempFolderName, true, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// A folder must be empty. The content of a file is deleted from the storage with its processed images.
  /// </remarks>
  public override async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
  {
    File file = await this.GetByIdAsync(id, this.EventInclusions, cancellationToken) ?? throw new ModelNotFoundException(typeof(File), [id]);

    if (IsTempFolder(file))
      throw Invalid(TempFolderChangedMessage);

    if (file.IsFolder && await this.Files.AnyAsync(f => f.ParentId == id, cancellationToken))
      throw Invalid("The folder isn't empty, delete its files and folders first.");

    // The record is deleted directly, as the base method hides the errors (and the content would be deleted then).
    try
    {
      await this.Files.Where(f => f.Id == id).ExecuteDeleteAsync(cancellationToken);
    }

    // A foreign key restricts the deletion. The transient errors (e.g. a deadlock) aren't about the file, so they are
    // thrown as they are.
    catch (DbException e) when (!e.IsTransient)
    {
      throw Invalid("The file can't be deleted, as it's used (e.g. by an entity of the app).");
    }

    // The record is deleted already, so the content is deleted even if the request is aborted. The content that can't
    // be deleted is logged, as it isn't deleted later (the cleanup checks only the recent uploads).
    if (file.StorageFilepath != null)
    {
      await this.DeleteQuietlyAsync(file.StorageFilepath);
      await this.DeleteCachedImagesAsync(file.StorageFilepath);
    }

    // The record is deleted without the base method, so the event is published here.
    await this.eventPublisher.PublishAsync(ModelEvent.Deleted(file));
  }

  /// <inheritdoc/>
  protected override bool AffectsContent(ModelEventAction action) => action != ModelEventAction.Created;

  // Returns the folder (null for the top level).
  private async Task<File?> GetFolderAsync(string? id, CancellationToken cancellationToken)
  {
    if (id == null)
      return null;

    File? folder = await this.GetByIdAsync(id, cancellationToken: cancellationToken);

    return folder?.IsFolder == true ? folder : throw Invalid("There is no such folder.");
  }

  // Creates the record of the file or folder with a new ID (if it has none) and the creation time.
  private async Task<File> CreateRecordAsync(File file, CancellationToken cancellationToken)
  {
    if (string.IsNullOrEmpty(file.Id))
      file.Id = FileIds.Create();

    file.Created = this.timeProvider.GetUtcNow().UtcDateTime;
    return await base.CreateAsync(file, cancellationToken);
  }

  // Returns the folder by its path in the parent folder (or on the top level), creating the missing folders.
  private async Task<File?> GetOrCreateFolderAsync(File? parent, string folderPath, CancellationToken cancellationToken)
  {
    File? folder = parent;

    foreach (string segment in folderPath.Split('/', StringSplitOptions.RemoveEmptyEntries))
    {
      string name = FilenameNormalizer.Normalize(segment);

      if (name.Length == 0)
        throw Invalid($"The folder path '{folderPath}' is invalid.");

      folder = await this.GetOrCreateFolderAsync(folder, name, false, cancellationToken);
    }

    return folder;
  }

  // Returns the folder with the name in the parent folder (or on the top level), creating it if there is no such one.
  private async Task<File> GetOrCreateFolderAsync(File? parent, string name, bool isPrivate, CancellationToken cancellationToken)
  {
    string? parentId = parent?.Id;
    Data.Entities.File? folder = await this.Files.AsNoTracking().FirstOrDefaultAsync(f => f.ParentId == parentId && f.Name == name, cancellationToken);

    if (folder != null)
      return folder.IsFolder ? new File(folder) : throw Invalid($"There is a file instead of the folder '{name}'.");

    if (IsTempFolder(parent))
      throw Invalid("The folders can't be created in the folder of the temporary files.");

    return await this.CreateRecordAsync(new File { Parent = parent, IsFolder = true, Name = name, IsPrivate = isPrivate || parent?.IsPrivate == true }, cancellationToken);
  }

  // Makes the content of the folder private, with the content of its subfolders.
  private async Task MakeContentPrivateAsync(string folderId, CancellationToken cancellationToken)
  {
    List<string> folderIds = [folderId];

    while (folderIds.Count != 0)
    {
      List<string> parentIds = folderIds;

      await this.Files.Where(f => parentIds.Contains(f.ParentId!)).ExecuteUpdateAsync(s => s.SetProperty(f => f.IsPrivate, true), cancellationToken);
      folderIds = await this.Files.Where(f => f.IsFolder && parentIds.Contains(f.ParentId!)).Select(f => f.Id).ToListAsync(cancellationToken);
    }
  }

  // Returns the name that isn't taken in the folder, adding a number to it if it's needed (e.g. "photo-1.jpg"). Only
  // the name itself and the numbered ones are read (and a few similar ones, e.g. "photo-best.jpg").
  private async Task<string> GetFreeNameAsync(string? parentId, string name, CancellationToken cancellationToken)
  {
    string nameWithoutExtension = Path.GetFileNameWithoutExtension(name);
    string extension = Path.GetExtension(name);
    string numberedNamePrefix = $"{nameWithoutExtension}-";
    HashSet<string> takenNames = (await this.Files
      .Where(f => f.ParentId == parentId && (f.Name == name || (f.Name.StartsWith(numberedNamePrefix) && f.Name.EndsWith(extension))))
      .Select(f => f.Name)
      .ToListAsync(cancellationToken)).ToHashSet();

    for (int i = 0; ; i++)
    {
      string freeName = i == 0 ? name : $"{nameWithoutExtension}-{i}{extension}";

      if (!takenNames.Contains(freeName))
        return freeName;
    }
  }

  // Checks whether the name is taken in the folder by another file or folder (than the one with the ID, if it's set).
  // The names are checked only here (a unique index can't be the same on all the databases, as they compare the
  // nulls of the top level differently), so two requests can still give the same name at the same moment, it's harmless
  // (the files are found by their IDs).
  private async Task<bool> IsNameTakenAsync(string? parentId, string name, string? fileId, CancellationToken cancellationToken)
  {
    return await this.Files.AnyAsync(f => f.ParentId == parentId && f.Name == name && f.Id != fileId, cancellationToken);
  }

  // Deletes the processed images of a file. They are in the directory named as the content of the file in the cache
  // (see StoragePaths.Cache). If they can't be deleted now, they stay there and it's logged (the cache can be cleared
  // any time).
  private async Task DeleteCachedImagesAsync(string storageFilepath)
  {
    try
    {
      IDirectoryProxy directoryProxy = this.fileStorage.CreateDirectoryProxy($"{StoragePaths.Cache}/{storageFilepath}");

      if (await directoryProxy.ExistsAsync(CancellationToken.None))
        await directoryProxy.DeleteAsync(recursive: true, CancellationToken.None);
    }

    catch (FileStorageException e)
    {
      this.logger.LogWarning(e, "The processed images of the deleted file {StorageFilepath} weren't deleted.", storageFilepath);
    }
  }

  // Deletes the content, as it's done while handling another error or after the record is deleted, so an error isn't
  // thrown, but it's logged (the content stays in the storage then).
  private async Task DeleteQuietlyAsync(string storageFilepath)
  {
    try
    {
      IFileProxy fileProxy = this.fileStorage.CreateFileProxy(storageFilepath);

      if (await fileProxy.ExistsAsync(CancellationToken.None))
        await fileProxy.DeleteAsync(CancellationToken.None);
    }

    catch (FileStorageException e)
    {
      this.logger.LogWarning(e, "The content {StorageFilepath} wasn't deleted from the storage.", storageFilepath);
    }
  }

  // Checks whether it's the folder of the temporary files. There are no folders inside it (see CreateAsync), so only
  // its direct content is temporary (FileCleanupService and ObjectService check it in the same way).
  private static bool IsTempFolder(File? folder)
  {
    return folder != null && folder.Parent == null && folder.Name == IFileService.TempFolderName;
  }

  private void CheckExtension(string filename)
  {
    // The options are bound for each module that registers them, so the list can have the extensions several times.
    if (!this.options.IsFileExtensionAllowed(filename))
      throw Invalid($"Allowed file types: {string.Join(", ", this.options.FileExtensions.Distinct())}.");
  }

  // Returns the normalized name of a folder or a renamed file (it's required, unlike the name of an uploaded file).
  private static string NormalizeName(string? name)
  {
    string normalizedName = FilenameNormalizer.Normalize(name);

    if (normalizedName.Length == 0)
      throw Invalid("The name is required.");

    return normalizedName;
  }

  // The validation error that isn't about a specific value.
  private static ValidationException Invalid(string message)
  {
    return new ValidationException([new ValidationFailure(string.Empty, message)]);
  }
}
