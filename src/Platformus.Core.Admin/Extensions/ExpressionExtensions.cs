// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Reflection;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of the property expressions.
/// </summary>
public static class ExpressionExtensions
{
  /// <summary>
  /// Gets the display name of the bound property from its <c>[Display]</c> attribute.
  /// </summary>
  /// <typeparam name="TValue">Property type.</typeparam>
  /// <param name="valueExpression">Expression of the bound property (e.g. <c>() => Model.Email</c>).</param>
  /// <returns>Display name, or <c>null</c> if there is no attribute or it isn't a property.</returns>
  public static string? GetDisplayName<TValue>(this Expression<Func<TValue>>? valueExpression)
  {
    if (valueExpression != null && valueExpression.Body is MemberExpression memberExpression)
      return (memberExpression.Member as PropertyInfo)?.GetCustomAttribute<DisplayAttribute>()?.GetName();

    return null;
  }

  /// <summary>
  /// Gets the dot-separated path of a property expression (e.g. "Parent.Name" for <c>x => x.Parent.Name</c>).
  /// </summary>
  /// <param name="property">Property expression or lambda.</param>
  /// <returns>Property path, or an empty string if it isn't a property access.</returns>
  public static string GetPropertyPath(this Expression? property)
  {
    IList<string> propertyNames = [];

    if (property is LambdaExpression lambdaExpression)
      property = lambdaExpression.Body;

    while (property is MemberExpression expression)
    {
      propertyNames.Insert(0, expression.Member.Name);
      property = expression.Expression;
    }

    return string.Join(".", propertyNames);
  }
}
