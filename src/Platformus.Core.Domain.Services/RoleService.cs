// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using Magicalizer.Domain.Services;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Models;
using Platformus.Core.Filters;

namespace Platformus.Core.Domain.Services;

/// <summary>
/// Role service.
/// </summary>
public class RoleService : Service<int, Data.Entities.Role, Role, RoleFilter>
{
  /// <summary>
  /// Creates the service.
  /// </summary>
  public RoleService(DbContext dbContext, IEnumerable<IQueryPrefilter<Data.Entities.Role, RoleFilter>>? queryPrefilters = null, IValidator<Role>? validator = null) : base(dbContext, queryPrefilters, validator) { }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position if it isn't set.
  /// </remarks>
  public override async Task<Role> CreateAsync(Role role, CancellationToken cancellationToken = default)
  {
    role.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.Role>(r => true, r => r.Position, cancellationToken);
    return await base.CreateAsync(role, cancellationToken);
  }
}
