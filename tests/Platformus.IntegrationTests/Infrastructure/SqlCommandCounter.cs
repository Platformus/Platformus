// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Counts the SQL commands executed by the database contexts.
/// </summary>
public class SqlCommandCounter : DbCommandInterceptor
{
  private int count;

  /// <summary>
  /// Number of the executed commands.
  /// </summary>
  public int Count => Volatile.Read(ref this.count);

  /// <summary>
  /// Resets the counter.
  /// </summary>
  public void Reset()
  {
    Interlocked.Exchange(ref this.count, 0);
  }

  /// <inheritdoc/>
  public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
  {
    Interlocked.Increment(ref this.count);
    return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
  }

  /// <inheritdoc/>
  public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
  {
    Interlocked.Increment(ref this.count);
    return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
  }

  /// <inheritdoc/>
  public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
  {
    Interlocked.Increment(ref this.count);
    return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
  }
}
