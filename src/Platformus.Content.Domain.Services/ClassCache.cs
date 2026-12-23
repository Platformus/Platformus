// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Data.Extensions;
using Magicalizer.Filters.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Filters;
using Platformus.Core.Data.Extensions;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Keeps all the classes with their members and API methods in memory, as every object request needs them and they
/// rarely change.
/// The services clear the cache when a class, member, or API method changes, and it expires after an hour anyway (e.g.
/// if the database was changed directly).
/// Each server has its own cache, so with several servers the changes reach the others within that time.
/// The cached classes are shared, so they must not be changed.
/// </summary>
public class ClassCache
{
  private const string CacheKey = "Platformus.Content.Classes";
  private static readonly TimeSpan Expiration = TimeSpan.FromHours(1);

  private readonly DbContext dbContext;
  private readonly IMemoryCache memoryCache;

  /// <summary>
  /// Creates the cache.
  /// </summary>
  public ClassCache(DbContext dbContext, IMemoryCache memoryCache)
  {
    this.dbContext = dbContext;
    this.memoryCache = memoryCache;
  }

  /// <summary>
  /// Returns all the classes, loading them into the cache if needed.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Classes with their members (ordered by position) and API methods.</returns>
  public async Task<IReadOnlyList<Class>> GetAllAsync(CancellationToken cancellationToken = default)
  {
    return (await this.memoryCache.GetOrCreateAsync(CacheKey, async entry => {
      entry.AbsoluteExpirationRelativeToNow = Expiration;

      List<Data.Entities.Class> classes = await this.dbContext.Set<Data.Entities.Class>()
        .AsNoTracking()
        .Include(c => c.Members)
        .Include(c => c.ApiMethods)
        .AsSplitQuery()
        .ToListAsync(cancellationToken);

      return classes.Select(c => {
        Class @class = new Class(c, mapMembers: true, mapObjects: false);

        @class.Members = @class.Members?.OrderBy(m => m.Position).ToList();
        return @class;
      }).ToList();
    }))!;
  }

  /// <summary>
  /// Returns the classes matching the filter.
  /// Equality filters by ID, code, or slug are applied to the cached classes, the others get the matching IDs from
  /// the database.
  /// </summary>
  /// <param name="filter">Class filter.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Matching cached classes.</returns>
  public async Task<List<Class>> GetAllAsync(ClassFilter filter, CancellationToken cancellationToken = default)
  {
    IReadOnlyList<Class> classes = await this.GetAllAsync(cancellationToken);

    if (IsSimple(filter))
    {
      return classes.Where(c =>
        (filter.Id == null || c.Id == filter.Id.Equals) &&
        (filter.Code == null || string.Equals(c.Code, filter.Code.Equals, StringComparison.OrdinalIgnoreCase)) &&
        (filter.Slug == null || string.Equals(c.Slug, filter.Slug.Equals, StringComparison.OrdinalIgnoreCase))
      ).ToList();
    }

    List<int> ids = await this.dbContext.Set<Data.Entities.Class>().ApplyFiltering(filter).Select(c => c.Id).ToListAsync(cancellationToken);

    return classes.Where(c => ids.Contains(c.Id)).ToList();
  }

  /// <summary>
  /// Returns the class matching the filter (see <see cref="GetAllAsync(ClassFilter, CancellationToken)"/>).
  /// </summary>
  /// <param name="filter">Class filter.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Cached class, or <c>null</c> if none matches.</returns>
  /// <exception cref="InvalidOperationException">The filter matches several classes.</exception>
  public async Task<Class?> GetAsync(ClassFilter filter, CancellationToken cancellationToken = default)
  {
    List<Class> classes = await this.GetAllAsync(filter, cancellationToken);

    if (classes.Count > 1)
      throw new InvalidOperationException("The class filter matches more than one class.");

    return classes.FirstOrDefault();
  }

  /// <summary>
  /// Returns a class from the cache.
  /// </summary>
  /// <param name="id">Class ID.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Class, or <c>null</c> if it doesn't exist.</returns>
  public async Task<Class?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
  {
    return (await this.GetAllAsync(cancellationToken)).FirstOrDefault(c => c.Id == id);
  }

  /// <summary>
  /// Returns the class of the objects related by the relation member.
  /// </summary>
  /// <param name="member">Relation member.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Cached related class, or <c>null</c> if it isn't set or doesn't exist.</returns>
  public async Task<Class?> GetRelatedClassAsync(Member member, CancellationToken cancellationToken = default)
  {
    int? classId = member.GetRelatedClassId();

    return classId == null ? null : await this.GetByIdAsync(classId.Value, cancellationToken);
  }

  /// <summary>
  /// Clears the cache, so the classes are loaded again on the next request.
  /// In a transaction, it's cleared once the transaction is committed (and not at all if it's rolled back), as another
  /// request could load the old classes into the cache before that.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// The current transaction isn't started by <see cref="DbContextExtensions.InTransactionAsync"/>.
  /// </exception>
  public Task ClearAsync()
  {
    return this.dbContext.AfterCommitAsync(() => {
      this.memoryCache.Remove(CacheKey);
      return Task.CompletedTask;
    });
  }

  // Whether the filter has only the conditions that can be checked in memory (the equality by ID, code, or slug), the
  // others are applied by the database.
  private static bool IsSimple(ClassFilter filter)
  {
    return filter.IsSingleton == null && filter.Name == null && filter.PluralName == null && filter.IsShownInMenu == null && filter.Members == null && filter.ApiMethods == null &&
      (filter.Id == null || filter.Id.Equals != null && filter.Id.NotEquals == null && filter.Id.From == null && filter.Id.To == null && filter.Id.In == null && filter.Id.NotIn == null && filter.Id.IsNull == null) &&
      IsEqualsOnly(filter.Code) && IsEqualsOnly(filter.Slug);
  }

  private static bool IsEqualsOnly(StringFilter? filter)
  {
    return filter == null || filter.Equals != null && filter.NotEquals == null && filter.Contains == null && filter.StartsWith == null && filter.EndsWith == null && filter.In == null && filter.NotIn == null && filter.IsNull == null;
  }
}
