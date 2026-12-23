// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for form handlers. Only the conditions that are set are applied.
/// </summary>
public class FormHandlerFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public IntegerFilter? Id { get; set; }

  /// <summary>
  /// Filters by form.
  /// </summary>
  public FormFilter? Form { get; set; }

  /// <summary>
  /// Filters by the C# class name.
  /// </summary>
  public StringFilter? CSharpClassName { get; set; }

  /// <summary>
  /// Filters by position.
  /// </summary>
  public IntegerFilter? Position { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FormHandlerFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FormHandlerFilter(IntegerFilter? id = null, FormFilter? form = null, StringFilter? cSharpClassName = null, IntegerFilter? position = null)
  {
    this.Id = id;
    this.Form = form;
    this.CSharpClassName = cSharpClassName;
    this.Position = position;
  }
}
