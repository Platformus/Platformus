// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Class API method service. Clears the class cache on changes, as the API methods are cached with the classes.
/// </summary>
public class ClassApiMethodService : EventPublishingService<int, string, Data.Entities.ClassApiMethod, ClassApiMethod, ClassApiMethodFilter>
{
  private readonly ClassCache classCache;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public ClassApiMethodService(DbContext dbContext, IEventPublisher eventPublisher, ClassCache classCache, IEnumerable<IQueryPrefilter<Data.Entities.ClassApiMethod, ClassApiMethodFilter>>? queryPrefilters = null, IValidator<ClassApiMethod>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
    this.classCache = classCache;
  }

  /// <inheritdoc/>
  public override async Task<ClassApiMethod> CreateAsync(ClassApiMethod classApiMethod, CancellationToken cancellationToken = default)
  {
    ClassApiMethod createdClassApiMethod = await base.CreateAsync(classApiMethod, cancellationToken);

    await this.classCache.ClearAsync();
    return createdClassApiMethod;
  }

  /// <inheritdoc/>
  public override async Task EditAsync(ClassApiMethod classApiMethod, CancellationToken cancellationToken = default)
  {
    await base.EditAsync(classApiMethod, cancellationToken);
    await this.classCache.ClearAsync();
  }

  /// <inheritdoc/>
  public override async Task DeleteAsync(int classId, string method, CancellationToken cancellationToken = default)
  {
    await base.DeleteAsync(classId, method, cancellationToken);
    await this.classCache.ClearAsync();
  }
}
