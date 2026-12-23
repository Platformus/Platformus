// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Checks that a value is unique in the database (e.g. the code of a role), so the validation fails with a clear
/// message instead of the database error of a unique index.
/// It's available on the server only, so the admin panel doesn't check the uniqueness (the server does when it's saved).
/// </summary>
public interface IUniquenessChecker
{
  /// <summary>
  /// Checks that there are no other entities with the value.
  /// </summary>
  /// <typeparam name="TEntity">Entity type.</typeparam>
  /// <param name="sameValue">
  /// Matches the other entities with the same value (e.g. <c>r =&gt; r.Code == code &amp;&amp; r.Id != id</c>,
  /// excluding the validated one).
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if there are no such entities.</returns>
  Task<bool> IsUniqueAsync<TEntity>(Expression<Func<TEntity, bool>> sameValue, CancellationToken cancellationToken = default) where TEntity : class;
}
