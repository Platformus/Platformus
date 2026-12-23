// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Core.Api.Events;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Api.Events;

/// <summary>
/// Sends the objects outside (e.g. to the webhooks) as the content API returns them, rather than as their DTOs (the
/// properties by the member IDs): <c>{ "classSlug": "posts", "id": 5, "cultures": { "en": { "id": 5, "title": ... },
/// "uk": { ... } } }</c>, the object in each culture, as the localizable values differ. A deleted object has only the
/// class slug and the ID.
/// </summary>
public class ObjectEventDataProvider : IEventDataProvider
{
  private readonly DbContext dbContext;
  private readonly ClassCache classCache;
  private readonly ObjectService objectService;

  /// <summary>
  /// Creates the provider.
  /// </summary>
  public ObjectEventDataProvider(DbContext dbContext, ClassCache classCache, ObjectService objectService)
  {
    this.dbContext = dbContext;
    this.classCache = classCache;
    this.objectService = objectService;
  }

  /// <inheritdoc/>
  public async Task<object?> GetDataAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (@event is not ModelEvent<Domain.Models.Object> objectEvent || objectEvent.Model.Class == null)
      return null;

    Class? @class = await this.classCache.GetByIdAsync(objectEvent.Model.Class.Id, cancellationToken);

    if (@class == null)
      return null;

    if (objectEvent.Action == ModelEventAction.Deleted)
      return new { ClassSlug = @class.Slug, objectEvent.Model.Id };

    List<string> cultureIds = await this.dbContext.Set<Core.Data.Entities.Culture>().Select(c => c.Id).ToListAsync(cancellationToken);
    Dictionary<string, Dictionary<string, object?>?> objects = [];

    foreach (string cultureId in cultureIds)
      objects[cultureId] = await this.objectService.GetByIdAsync(@class, objectEvent.Model.Id, cultureId, cancellationToken: cancellationToken);

    return new { ClassSlug = @class.Slug, objectEvent.Model.Id, Cultures = objects };
  }
}
