// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using Platformus.Core.Admin.Extensions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Base of the builders of nested property paths.
/// </summary>
/// <typeparam name="TObject">Root object type.</typeparam>
/// <typeparam name="TResult">Type of the built result.</typeparam>
public abstract class PropertyPathBuilderBase<TObject, TResult>
  where TObject : class
  where TResult : class
{
  /// <summary>
  /// Creates the result from the path.
  /// </summary>
  protected readonly Func<string, TResult> resultFactory;

  /// <summary>
  /// Path built so far. It's shared with the nested builders, so they extend the same path.
  /// </summary>
  protected readonly IList<Expression> propertyPath;

  /// <summary>
  /// Creates a builder.
  /// </summary>
  /// <param name="resultFactory">Creates the result from the path.</param>
  /// <param name="propertyPath">Path built so far.</param>
  public PropertyPathBuilderBase(Func<string, TResult> resultFactory, IList<Expression>? propertyPath = null)
  {
    this.resultFactory = resultFactory;
    this.propertyPath = propertyPath ?? [];
  }

  /// <summary>
  /// Builds the result from the property path.
  /// </summary>
  /// <returns>Result.</returns>
  public TResult Build()
  {
    return this.resultFactory(string.Join(".", this.propertyPath.Select(e => e.GetPropertyPath())));
  }
}
