// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Platformus.Core.Api.Dto.Validators;

namespace Platformus.Core.Api.Validation;

/// <summary>
/// Checks the uniqueness of the values in the database. The values are compared by the database (e.g. ignoring case if
/// its collation does), the same way its unique indexes compare them.
/// </summary>
public class UniquenessChecker : IUniquenessChecker
{
  private readonly DbContext dbContext;

  /// <summary>
  /// Creates the checker.
  /// </summary>
  public UniquenessChecker(DbContext dbContext)
  {
    this.dbContext = dbContext;
  }

  /// <inheritdoc/>
  public async Task<bool> IsUniqueAsync<TEntity>(Expression<Func<TEntity, bool>> sameValue, CancellationToken cancellationToken = default) where TEntity : class
  {
    return !await this.dbContext.Set<TEntity>().AnyAsync(sameValue, cancellationToken);
  }
}
