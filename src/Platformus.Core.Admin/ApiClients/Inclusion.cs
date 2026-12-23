// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Admin.Extensions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Related objects to include in an API response, as a property path (e.g. "Members.MemberType").
/// </summary>
/// <typeparam name="TDto">DTO type.</typeparam>
public class Inclusion<TDto> where TDto : class, IDto
{
  /// <summary>
  /// Dot-separated property path.
  /// </summary>
  public string PropertyPath { get; }

  /// <summary>
  /// Creates an inclusion from a property expression.
  /// </summary>
  /// <param name="property">Property to include (e.g. <c>c => c.Members</c>).</param>
  public Inclusion(Expression<Func<TDto, object?>> property)
  {
    this.PropertyPath = property.GetPropertyPath();
  }

  /// <summary>
  /// Creates an inclusion from a property path.
  /// </summary>
  /// <param name="propertyPath">Dot-separated property path.</param>
  public Inclusion(string propertyPath)
  {
    this.PropertyPath = propertyPath;
  }
}
