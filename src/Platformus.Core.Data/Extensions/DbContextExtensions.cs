// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Platformus.Core.Data.Extensions;

/// <summary>
/// Data access helpers.
/// </summary>
public static class DbContextExtensions
{
  // The transaction states of the database contexts. The contexts are weak keys, so a state is collected with its context.
  private static readonly ConditionalWeakTable<DbContext, TransactionState> TransactionStates = new();

  /// <summary>
  /// Returns the position after the last of the siblings.
  /// </summary>
  /// <typeparam name="TEntity">Entity type.</typeparam>
  /// <param name="dbContext">Database context.</param>
  /// <param name="siblings">Selects the siblings.</param>
  /// <param name="position">Selects the position.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Next position, 1 if there are no siblings.</returns>
  public static async Task<int> GetNextPositionAsync<TEntity>(this DbContext dbContext, Expression<Func<TEntity, bool>> siblings, Expression<Func<TEntity, int?>> position, CancellationToken cancellationToken = default) where TEntity : class
  {
    return (await dbContext.Set<TEntity>().Where(siblings).MaxAsync(position, cancellationToken) ?? 0) + 1;
  }

  /// <summary>
  /// Replaces the entities matching the predicate with the given ones: a set-based delete, then an insert, in a
  /// transaction (or in the current one if it exists).
  /// </summary>
  /// <typeparam name="TEntity">Entity type.</typeparam>
  /// <param name="dbContext">Database context.</param>
  /// <param name="predicate">Selects the entities to delete.</param>
  /// <param name="entities">Entities to insert.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public static async Task ReplaceAsync<TEntity>(this DbContext dbContext, Expression<Func<TEntity, bool>> predicate, IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) where TEntity : class
  {
    await dbContext.InTransactionAsync(async () => {
      await dbContext.Set<TEntity>().Where(predicate).ExecuteDeleteAsync(cancellationToken);
      dbContext.Set<TEntity>().AddRange(entities);
      await dbContext.SaveChangesAsync(cancellationToken);
    }, cancellationToken);
  }

  /// <summary>
  /// Runs the action in a transaction, or in the current one if it exists.
  /// The execution strategy may retry the whole action, so it must be repeatable.
  /// When the transaction is committed, the actions added by <see cref="AfterCommitAsync"/> are run. If it fails, they
  /// are discarded.
  /// </summary>
  /// <param name="dbContext">Database context.</param>
  /// <param name="action">Action to run.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public static async Task InTransactionAsync(this DbContext dbContext, Func<Task> action, CancellationToken cancellationToken = default)
  {
    if (dbContext.Database.CurrentTransaction != null)
    {
      await action();
      return;
    }

    IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
    TransactionState state = TransactionStates.GetOrCreateValue(dbContext);

    try
    {
      await strategy.ExecuteAsync(async ct => {
        // A retried action adds its actions again.
        state.AfterCommitActions.Clear();

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(ct);

        state.Transaction = transaction;
        await action();
        // The work is done, so it's committed even if the operation is canceled (e.g. the files are moved already).
        await transaction.CommitAsync(CancellationToken.None);
      }, cancellationToken);
    }

    catch
    {
      state.AfterCommitActions.Clear();
      throw;
    }

    finally
    {
      state.Transaction = null;
    }

    // The actions run after the transaction is disposed, so they can use the database context. They aren't canceled, as
    // the changes are already saved.
    List<Func<Task>> actions = [.. state.AfterCommitActions];

    state.AfterCommitActions.Clear();

    foreach (Func<Task> afterCommitAction in actions)
      await afterCommitAction();
  }

  /// <summary>
  /// Runs the action after the current transaction is committed (e.g. to publish the events only about the saved
  /// changes), or right away if there is no transaction.
  /// Only the transactions started by <see cref="InTransactionAsync"/> are tracked, as EF Core doesn't notify about the
  /// commits without the interceptors added to the context options by the app.
  /// </summary>
  /// <param name="dbContext">Database context.</param>
  /// <param name="action">
  /// Action to run. It mustn't throw (e.g. it logs the errors), as the changes are already saved when it runs.
  /// </param>
  /// <exception cref="InvalidOperationException">
  /// The current transaction isn't started by <see cref="InTransactionAsync"/>, so its commit can't be seen (the action
  /// would run before the changes are saved, or never).
  /// </exception>
  public static async Task AfterCommitAsync(this DbContext dbContext, Func<Task> action)
  {
    IDbContextTransaction? currentTransaction = dbContext.Database.CurrentTransaction;

    if (currentTransaction == null)
    {
      await action();
      return;
    }

    if (!TransactionStates.TryGetValue(dbContext, out TransactionState? state) || state.Transaction?.TransactionId != currentTransaction.TransactionId)
      throw new InvalidOperationException(
        "The current transaction isn't started by InTransactionAsync, so the events can't be published after its commit. " +
        "Start the transaction by dbContext.InTransactionAsync(...) instead of BeginTransaction."
      );

    state.AfterCommitActions.Add(action);
  }

  // The transaction started by InTransactionAsync and the actions to run after it's committed.
  private sealed class TransactionState
  {
    public IDbContextTransaction? Transaction { get; set; }
    public List<Func<Task>> AfterCommitActions { get; } = [];
  }
}
