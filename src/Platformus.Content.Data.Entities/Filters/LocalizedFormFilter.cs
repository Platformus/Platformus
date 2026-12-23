// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;
using Platformus.Core.Filters;

namespace Platformus.Content.Filters;

/// <summary>
/// Filter for form localizations. Only the conditions that are set are applied.
/// </summary>
public class LocalizedFormFilter : IFilter
{
  /// <summary>
  /// Filters by form.
  /// </summary>
  public FormFilter? Form { get; set; }

  /// <summary>
  /// Filters by culture.
  /// </summary>
  public CultureFilter? Culture { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public LocalizedFormFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public LocalizedFormFilter(FormFilter? form = null, CultureFilter? culture = null)
  {
    this.Form = form;
    this.Culture = culture;
  }
}
