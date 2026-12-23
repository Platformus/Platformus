// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Builder of property paths that starts from the root object.
/// </summary>
/// <typeparam name="TObject">Root object type.</typeparam>
/// <typeparam name="TResult">Type of the built result.</typeparam>
public class PropertyPathBuilder<TObject, TResult> : PropertyPathBuilderBase<TObject, TResult>
  where TObject : class
  where TResult : class
{
  /// <summary>
  /// Creates a builder.
  /// </summary>
  /// <param name="resultFactory">Creates the result from the path.</param>
  public PropertyPathBuilder(Func<string, TResult> resultFactory) : base(resultFactory)
  {
  }

  /// <summary>
  /// Adds a property of the root object to the path.
  /// </summary>
  /// <typeparam name="TProperty">Property type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public virtual NestedPropertyPathBuilder<TObject, TProperty, TResult> Add<TProperty>(Expression<Func<TObject, TProperty?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the root object to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public NestedPropertyPathBuilder<TObject, TProperty, TResult> Add<TProperty>(Expression<Func<TObject, IList<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the root object to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public NestedPropertyPathBuilder<TObject, TProperty, TResult> Add<TProperty>(Expression<Func<TObject, ICollection<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }

  /// <summary>
  /// Adds a collection property of the root object to the path.
  /// </summary>
  /// <typeparam name="TProperty">Element type.</typeparam>
  /// <param name="property">Property to add.</param>
  /// <returns>Builder to add the nested properties.</returns>
  public virtual NestedPropertyPathBuilder<TObject, TProperty, TResult> Add<TProperty>(Expression<Func<TObject, IEnumerable<TProperty>?>> property)
    where TProperty : class
  {
    this.propertyPath.Add(property.Body);
    return new NestedPropertyPathBuilder<TObject, TProperty, TResult>(this.resultFactory, this.propertyPath);
  }
}
