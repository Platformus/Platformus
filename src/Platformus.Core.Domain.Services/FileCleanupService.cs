// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Core.Domain.Services;

/// <summary>
/// Deletes the abandoned files soon after the start and then every hour: the temporary ones older than
/// <see cref="FileStorageOptions.TemporaryFileLifetime"/> (uploaded for the objects that weren't saved), and the
/// content in the storage without the records (e.g. left by a failed upload).
/// </summary>
public class FileCleanupService : BackgroundService
{
  // The storage is checked only for the last days (but not the current and the previous one, as the content of a new
  // file is written before its record is created), so it isn't read entirely every hour.
  private const int FirstCheckedDay = 2;
  private const int LastCheckedDay = 8;

  // The first cleanup is soon after the start, as an idle app can be stopped (e.g. by IIS after 20 minutes) and never
  // live an hour.
  private static readonly TimeSpan FirstRunDelay = TimeSpan.FromMinutes(5);
  private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

  private readonly IServiceScopeFactory serviceScopeFactory;
  private readonly IOptions<FileStorageOptions> options;
  private readonly ILogger<FileCleanupService> logger;
  private readonly TimeProvider timeProvider;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public FileCleanupService(IServiceScopeFactory serviceScopeFactory, IOptions<FileStorageOptions> options, ILogger<FileCleanupService> logger, TimeProvider timeProvider)
  {
    this.serviceScopeFactory = serviceScopeFactory;
    this.options = options;
    this.logger = logger;
    this.timeProvider = timeProvider;
  }

  /// <summary>
  /// Deletes the abandoned files now.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task CleanUpAsync(CancellationToken cancellationToken = default)
  {
    await using AsyncServiceScope scope = this.serviceScopeFactory.CreateAsyncScope();
    DbContext dbContext = scope.ServiceProvider.GetRequiredService<DbContext>();
    DateTime now = this.timeProvider.GetUtcNow().UtcDateTime;

    await this.DeleteTemporaryFilesAsync(dbContext, scope.ServiceProvider.GetRequiredService<IFileService>(), now, cancellationToken);
    await DeleteOrphanedContentAsync(dbContext, scope.ServiceProvider.GetRequiredService<IFileStorage>(), now, cancellationToken);
  }

  /// <inheritdoc/>
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    try
    {
      await Task.Delay(FirstRunDelay, this.timeProvider, stoppingToken);

      using PeriodicTimer timer = new PeriodicTimer(Interval, this.timeProvider);

      do
      {
        try
        {
          await this.CleanUpAsync(stoppingToken);
        }

        // An error (even a timeout of the database) doesn't stop the next runs, only the stopping of the app does.
        catch (Exception e) when (!stoppingToken.IsCancellationRequested)
        {
          this.logger.LogError(e, "The abandoned files weren't deleted.");
        }
      }
      while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    catch (OperationCanceledException)
    {
    }
  }

  // Deletes the temporary files older than their lifetime (with the processed images and the events, as usual).
  private async Task DeleteTemporaryFilesAsync(DbContext dbContext, IFileService fileService, DateTime now, CancellationToken cancellationToken)
  {
    DateTime created = now - this.options.Value.TemporaryFileLifetime;
    List<string> ids = await dbContext.Set<Data.Entities.File>()
      .Where(f => !f.IsFolder && f.Parent!.ParentId == null && f.Parent.Name == IFileService.TempFolderName && f.Created < created)
      .Select(f => f.Id)
      .ToListAsync(cancellationToken);

    foreach (string id in ids)
    {
      // The file can be moved, deleted or used meanwhile, then it's just skipped.
      try
      {
        await fileService.DeleteAsync(id, cancellationToken);
      }

      catch (Exception e) when (e is ModelNotFoundException or ValidationException)
      {
      }
    }
  }

  // Deletes the content in the checked date directories of the storage that has no records.
  private static async Task DeleteOrphanedContentAsync(DbContext dbContext, IFileStorage fileStorage, DateTime now, CancellationToken cancellationToken)
  {
    for (int day = FirstCheckedDay; day <= LastCheckedDay; day++)
    {
      string directoryPath = StoragePaths.GetDirectoryPath(now.AddDays(-day));
      IEnumerable<IFileProxy> fileProxies;

      try
      {
        fileProxies = await fileStorage.CreateDirectoryProxy(directoryPath).GetFileProxiesAsync(cancellationToken);
      }

      catch (Abstractions.FileStorage.DirectoryNotFoundException)
      {
        continue;
      }

      string prefix = $"{directoryPath}/";
      HashSet<string> storageFilepaths = (await dbContext.Set<Data.Entities.File>()
        .Where(f => f.StorageFilepath != null && f.StorageFilepath.StartsWith(prefix))
        .Select(f => f.StorageFilepath!)
        .ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

      foreach (IFileProxy fileProxy in fileProxies.Where(fp => !storageFilepaths.Contains(prefix + fp.Filename)))
      {
        try
        {
          await fileProxy.DeleteAsync(cancellationToken);
        }

        catch (FileStorageException)
        {
        }
      }
    }
  }
}
