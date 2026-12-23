// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for the objects (see <c>Platformus.Content.Domain.Services.ObjectService</c>). The methods that get the class
/// separately (e.g. <c>GetAllAsync(@class, filter)</c>) ignore <see cref="Class"/>.
/// </summary>
public class ObjectFilter
{
  /// <summary>
  /// Filters by object ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Class of the objects. Required, must match exactly one class.
  /// </summary>
  public ClassFilter? Class { get; set; }

  /// <summary>
  /// Filters by publication status. Both the published objects and the drafts are returned if not set.
  /// </summary>
  public BooleanFilter? IsPublished { get; set; }

  /// <summary>
  /// Filters by creation time. The times without a time zone (or offset) are UTC.
  /// </summary>
  public DateTimeFilter? Created { get; set; }

  /// <summary>
  /// Filters by last change time. The times without a time zone (or offset) are UTC.
  /// </summary>
  public DateTimeFilter? Modified { get; set; }

  /// <summary>
  /// Filters by URL: the object that has it as the value of a URL member (see <c>MemberTypes.Url</c>).
  /// </summary>
  public string? Url { get; set; }

  /// <summary>
  /// Filters by member codes:
  /// <see cref="StringFilter"/> for text, HTML, image and file members, <see cref="DecimalFilter"/> for numbers, <see
  /// cref="BooleanFilter"/> for flags, <see cref="DateTimeFilter"/> for dates, and <see cref="IntegerFilter"/> for
  /// relations.
  /// </summary>
  public Dictionary<string, IFilter>? Members { get; set; }
}
