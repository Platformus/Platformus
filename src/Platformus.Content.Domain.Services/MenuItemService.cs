// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Menu item service. Maintains the item paths and the nesting limit.
/// The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class MenuItemService : EventPublishingService<int, Data.Entities.MenuItem, MenuItem, MenuItemFilter>
{
  /// <inheritdoc/>
  protected override IEnumerable<IInclusion<MenuItem>>? EventInclusions => [new InclusionBuilder<MenuItem>().Add(mi => mi.LocalizedMenuItems).Build()];

  /// <summary>
  /// Creates the service.
  /// </summary>
  public MenuItemService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.MenuItem, MenuItemFilter>>? queryPrefilters = null, IValidator<MenuItem>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Sets the path from the parent and assigns the next position among the siblings if it isn't set.
  /// </remarks>
  /// <exception cref="ValidationException">
  /// The parent belongs to another menu, or the item would be nested deeper than the menu allows.
  /// </exception>
  public override async Task<MenuItem> CreateAsync(MenuItem menuItem, CancellationToken cancellationToken = default)
  {
    int menuId = menuItem.Menu?.Id ?? 0;
    int? parentId = menuItem.Parent?.Id;
    string path = "/";

    if (menuItem.Parent != null)
    {
      var parent = await this.dbContext.Set<Data.Entities.MenuItem>()
        .Where(mi => mi.Id == menuItem.Parent.Id)
        .Select(mi => new { mi.MenuId, mi.Path })
        .FirstOrDefaultAsync(cancellationToken);

      if (parent == null || parent.MenuId != menuId)
        throw new ValidationException("The parent menu item must belong to the same menu.");

      path = parent.Path + menuItem.Parent.Id + "/";
    }

    int maxDepth = await this.dbContext.Set<Data.Entities.Menu>()
      .Where(m => m.Id == menuId)
      .Select(m => m.MaxDepth)
      .FirstOrDefaultAsync(cancellationToken);

    if (path.Count(c => c == '/') > maxDepth)
      throw new ValidationException($"The menu items can't be nested deeper than {maxDepth} levels.");

    menuItem.Path = path;
    menuItem.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.MenuItem>(mi => mi.MenuId == menuId && mi.ParentId == parentId, mi => mi.Position, cancellationToken);
    return await base.CreateAsync(menuItem, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Replaces all the localizations if they are set, otherwise keeps them.
  /// </remarks>
  public override async Task EditAsync(MenuItem menuItem, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.LocalizedMenuItem>? localizedMenuItems = menuItem.LocalizedMenuItems?.Select(lmi => lmi.ToEntity()).ToList();

    menuItem.LocalizedMenuItems = null;

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(menuItem, cancellationToken);

      if (localizedMenuItems == null) return;

      localizedMenuItems.ForEach(lmi => lmi.MenuItemId = menuItem.Id);
      await this.dbContext.ReplaceAsync(lmi => lmi.MenuItemId == menuItem.Id, localizedMenuItems, cancellationToken);
    }, cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Deletes the nested items too.
  /// </remarks>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    string path = await this.dbContext.Set<Data.Entities.MenuItem>()
      .Where(mi => mi.Id == id)
      .Select(mi => mi.Path)
      .FirstOrDefaultAsync(cancellationToken) ?? throw new ModelNotFoundException(typeof(MenuItem), [id]);

    string subitemsPath = path + id + "/";
    MenuItem? menuItem = await this.GetByIdAsync(id, this.EventInclusions, cancellationToken);

    await this.dbContext.Set<Data.Entities.MenuItem>()
      .Where(mi => mi.Id == id || mi.Path.StartsWith(subitemsPath))
      .ExecuteDeleteAsync(cancellationToken);

    // The event is published for the item only, its subitems are deleted with it.
    if (menuItem != null)
      await this.eventPublisher.PublishAsync(ModelEvent.Deleted(menuItem));
  }
}
