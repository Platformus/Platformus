// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Class service. Clears the class cache on changes, and keeps the permissions of the objects of each class (see
/// <see cref="Permissions.ContentViewOf"/> and <see cref="Permissions.ContentManageOf"/>): creates them with the class,
/// updates them with it (they are kept by the code, so a class saved again gets them if they are missing), and deletes
/// them with it.
/// </summary>
public class ClassService : EventPublishingService<int, Data.Entities.Class, Class, ClassFilter>
{
  // The permissions of the classes follow the content ones in the lists.
  private const int PermissionPosition = 30;

  private readonly ClassCache classCache;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ClassService(DbContext dbContext, IEventPublisher eventPublisher, ClassCache classCache, IEnumerable<IQueryPrefilter<Data.Entities.Class, ClassFilter>>? queryPrefilters = null, IValidator<Class>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
    this.classCache = classCache;
  }

  /// <inheritdoc/>
  public override async Task<Class> CreateAsync(Class @class, CancellationToken cancellationToken = default)
  {
    Class? createdClass = null;

    await this.dbContext.InTransactionAsync(async () => {
      createdClass = await base.CreateAsync(@class, cancellationToken);
      await this.SavePermissionsAsync(null, createdClass, cancellationToken);
    }, cancellationToken);

    await this.classCache.ClearAsync();
    return createdClass!;
  }

  /// <inheritdoc/>
  public override async Task EditAsync(Class @class, CancellationToken cancellationToken = default)
  {
    // A class becomes a singleton only if it has one object at most, as the others couldn't be opened then.
    if (@class.IsSingleton && await this.dbContext.Set<Data.Entities.Object>().CountAsync(o => o.ClassId == @class.Id, cancellationToken) > 1)
      throw new ValidationException([new ValidationFailure(nameof(Class.IsSingleton), "The class has several objects, so it can't be a singleton.")]);

    string? code = await this.dbContext.Set<Data.Entities.Class>().Where(c => c.Id == @class.Id).Select(c => c.Code).FirstOrDefaultAsync(cancellationToken);

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(@class, cancellationToken);
      await this.SavePermissionsAsync(code, @class, cancellationToken);
    }, cancellationToken);

    await this.classCache.ClearAsync();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Deletes the class with its members and objects, and the relations of other objects to them. One event is published
  /// for the class, not one per object. The relation members of other classes that relate to it stay: they have no
  /// related class then (and no values), until it's set again.
  /// </remarks>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    // The class is deleted without the base method, so the event is published here.
    Class? @class = await this.GetByIdAsync(id, this.EventInclusions, cancellationToken);

    await this.dbContext.InTransactionAsync(async () => {
      // The permissions of the objects of the class are deleted with their assignments to the roles (the database
      // cascades them).
      string? code = await this.dbContext.Set<Data.Entities.Class>().Where(c => c.Id == id).Select(c => c.Code).FirstOrDefaultAsync(cancellationToken);

      if (code != null)
      {
        string[] permissionCodes = [Permissions.ContentViewOf(code), Permissions.ContentManageOf(code)];

        await this.dbContext.Set<Core.Data.Entities.Permission>().Where(p => permissionCodes.Contains(p.Code)).ExecuteDeleteAsync(cancellationToken);
      }

      // The database doesn't cascade these deletes, as there are several delete paths to the properties.
      await this.dbContext.Set<Data.Entities.Property>().Where(p => p.ObjectValue!.ClassId == id).ExecuteDeleteAsync(cancellationToken);
      await this.dbContext.Set<Data.Entities.Property>().Where(p => p.Object!.ClassId == id).ExecuteDeleteAsync(cancellationToken);
      await this.dbContext.Set<Data.Entities.Object>().Where(o => o.ClassId == id).ExecuteDeleteAsync(cancellationToken);

      // Nothing is deleted if the class doesn't exist (the transaction is rolled back).
      if (await this.dbContext.Set<Data.Entities.Class>().Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken) == 0)
        throw new ModelNotFoundException(typeof(Class), [id]);
    }, cancellationToken);

    await this.classCache.ClearAsync();

    if (@class != null)
      await this.eventPublisher.PublishAsync(ModelEvent.Deleted(@class));
  }

  // Creates the permissions of the objects of the class, or updates the existing ones (found by the previous code of
  // the class, so they are renamed with it, or by the current one). The previous code is null for a new class.
  private async Task SavePermissionsAsync(string? previousCode, Class @class, CancellationToken cancellationToken)
  {
    (Func<string, string> GetCode, string Name)[] permissions = [
      (Permissions.ContentViewOf, $"View content: {@class.PluralName ?? @class.Name}"),
      (Permissions.ContentManageOf, $"Manage content: {@class.PluralName ?? @class.Name}")
    ];

    foreach ((Func<string, string> getCode, string name) in permissions)
    {
      string code = getCode(@class.Code!);
      string previousPermissionCode = getCode(previousCode ?? @class.Code!);
      Core.Data.Entities.Permission? permission = await this.dbContext.Set<Core.Data.Entities.Permission>()
        .FirstOrDefaultAsync(p => p.Code == code || p.Code == previousPermissionCode, cancellationToken);

      if (permission == null)
        this.dbContext.Add(new Core.Data.Entities.Permission { Name = name, Code = code, Position = PermissionPosition });

      else
      {
        permission.Code = code;
        permission.Name = name;
      }
    }

    await this.dbContext.SaveChangesAsync(cancellationToken);
  }
}
