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
/// Menu service. The changes are published as the model events (see
/// <see cref="EventPublishingService{TKey, TEntity, TModel, TFilter}"/>).
/// </summary>
public class MenuService : EventPublishingService<int, Data.Entities.Menu, Menu, MenuFilter>
{
  /// <summary>
  /// Creates the service.
  /// </summary>
  public MenuService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Data.Entities.Menu, MenuFilter>>? queryPrefilters = null, IValidator<Menu>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }
}
