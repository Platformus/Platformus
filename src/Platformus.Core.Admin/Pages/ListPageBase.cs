// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Services.Abstractions;

namespace Platformus.Core.Admin.Pages;

/// <summary>
/// Base page of a list that is filtered, sorted, and paged by the URL query parameters.
/// The list is loaded once per URL change (both the page parameters and the location changes trigger it).
/// </summary>
public abstract class ListPageBase : PageBase, IDisposable
{
  /// <summary>
  /// Sorting from the URL: the property path, prefixed with "-" for the descending order (e.g. "-created").
  /// </summary>
  [Parameter, SupplyParameterFromQuery] public string? Sort { get; set; }

  /// <summary>
  /// Number of the items to skip from the URL (the page start).
  /// </summary>
  [Parameter, SupplyParameterFromQuery] public int? Offset { get; set; }

  /// <summary>
  /// Page size from the URL.
  /// </summary>
  [Parameter, SupplyParameterFromQuery] public int? Limit { get; set; }

  /// <summary>
  /// Creates the filters from the URL query parameters.
  /// </summary>
  [Inject] protected IFilterMapper FilterMapper { get; set; } = default!;

  /// <inheritdoc/>
  /// <remarks>
  /// Also unsubscribes from the location changes.
  /// </remarks>
  public override void Dispose()
  {
    this.NavigationManager.LocationChanged -= this.OnLocationChanged;
    base.Dispose();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The list is loaded in OnParametersSetAsync (see the base class), which is called right after this method.
  /// </remarks>
  protected override Task OnInitializedAsync()
  {
    this.NavigationManager.LocationChanged += this.OnLocationChanged;
    return base.OnInitializedAsync();
  }

  // The event handler can't be awaited, so the list is loaded on the renderer, which gets the errors as the ones of the
  // lifecycle methods (otherwise they would be lost).
  private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
  {
    // Another page is opened.
    if (GetPath(e.Location) != GetPath(this.LoadedUri)) return;

    // The sorting or paging changed: these are the page parameters, so the list is loaded in OnParametersSetAsync with
    // their new values.
    if (!this.AreParametersActual(e.Location)) return;

    // Only the filter changed (it is not a page parameter, so OnParametersSetAsync is not called).
    _ = this.InvokeAsync(async () => {
      try
      {
        await this.LoadIfUriChangedAsync();
        this.StateHasChanged();
      }

      catch (Exception exception)
      {
        await this.DispatchExceptionAsync(exception);
      }
    });
  }

  private bool AreParametersActual(string uri)
  {
    Dictionary<string, string> query = QueryHelpers.ParseQuery(new Uri(uri).Query)
      .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToString(), StringComparer.OrdinalIgnoreCase);

    return query.GetValueOrDefault("sort") == this.Sort && query.GetValueOrDefault("offset") == this.Offset?.ToString(CultureInfo.InvariantCulture) && query.GetValueOrDefault("limit") == this.Limit?.ToString(CultureInfo.InvariantCulture);
  }

  private static string? GetPath(string? uri)
  {
    return uri == null ? null : new Uri(uri).AbsolutePath;
  }
}

/// <summary>
/// Base page of a list of items that are loaded and deleted with the API client.
/// </summary>
/// <typeparam name="TKey">Key type.</typeparam>
/// <typeparam name="TDto">DTO type.</typeparam>
/// <typeparam name="TFilter">Filter type.</typeparam>
public abstract class ListPageBase<TKey, TDto, TFilter> : ListPageBase
  where TDto : class, IDto, new()
  where TFilter : class, IFilter, new()
{
  /// <summary>
  /// API client of the items.
  /// </summary>
  [Inject] protected IApiClient1K<TKey, TDto, TFilter> ApiClient { get; set; } = default!;

  /// <summary>
  /// Asks for the confirmation, deletes the item, and reloads the list.
  /// </summary>
  /// <param name="id">Item key.</param>
  protected Task DeleteAsync(TKey id)
  {
    return this.DeleteAsync(this.ApiClient, id);
  }

  /// <summary>
  /// Asks for the confirmation, deletes the items (e.g. the selected rows) one by one, and reloads the list.
  /// </summary>
  /// <param name="items">Items to delete.</param>
  /// <param name="getId">Gets the key of an item.</param>
  protected Task DeleteAsync(IReadOnlyCollection<TDto> items, Func<TDto, TKey> getId)
  {
    return this.DeleteAsync(items, item => this.ApiClient.DeleteAsync(getId(item)));
  }
}
