// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Builder of property paths that continues from a nested property.
/// </summary>
/// <typeparam name="TRootObject">Root object type.</typeparam>
/// <typeparam name="TObject">Type of the last added property.</typeparam>
/// <typeparam name="TResult">Type of the built result.</typeparam>
public class NestedPropertyPathBuilder<TRootObject, TObject, TResult> : PropertyPathBuilderBase<TRootObject, TResult>
  where TRootObject : class
  where TObject : class
  where TResult : class
{
  /// <summary>
  /// Creates a builder that continues the path.
  /// </summary>
  /// <param name="resultFactory">Creates the result from the path.</param>
  /// <param name="propertyPath">Path built so far.</param>
  public NestedPropertyPathBuilder(Func<string, TResult> resultFactory, IList<Expression> propertyPath) : base(resultFactory, propertyPath)
  {
  }

  /// <summary>
  /// Adds a property of the last added property to the path.
  /// </summary>
  /// <typeparam name="TProperty">Property type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public virtual NestedPropertyPathBuilder<TRootObject, TProperty, TResult> ThenAdd<TProperty>(Expression<Func<TObject, TProperty?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TRootObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the last added property to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public NestedPropertyPathBuilder<TRootObject, TProperty, TResult> ThenAdd<TProperty>(Expression<Func<TObject, IList<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TRootObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the last added property to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public NestedPropertyPathBuilder<TRootObject, TProperty, TResult> ThenAdd<TProperty>(Expression<Func<TObject, ICollection<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TRootObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the last added property to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public virtual NestedPropertyPathBuilder<TRootObject, TProperty, TResult> ThenAdd<TProperty>(Expression<Func<TObject, IEnumerable<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TRootObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }
}
