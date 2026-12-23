// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Components;
using Platformus.Core.Admin.Extensions;
using Platformus.Core.Admin.Services;

namespace Platformus.Core.Admin.Pages;

/// <summary>
/// Base page: loads the data and deletes the items after the confirmation.
/// The data is loaded once per URL change, so the page is reloaded when another item is opened by the same page (e.g.
/// from "/objects/posts/3" to "/objects/categories/2").
/// To delete the items, the page must contain <c>&lt;ConfirmDialog @ref="Dialog" /&gt;</c>.
/// The bulk actions (e.g. on the selected rows of a table) are run on the items one by one with the same API methods as
/// the single ones, so the permissions, validation, and events are the same, and the result is shown in a toast.
/// </summary>
public abstract class PageBase : ComponentBase, IDisposable
{
  /// <summary>
  /// Navigates between the pages.
  /// </summary>
  [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

  /// <summary>
  /// Localizer of the core resources (e.g. the common texts of the buttons).
  /// </summary>
  [Inject] protected IStringLocalizer<Resources.Core> CoreLocalizer { get; set; } = default!;

  /// <summary>
  /// Shows the results of the bulk actions.
  /// </summary>
  [Inject] protected ToastService ToastService { get; set; } = default!;

  /// <summary>
  /// Checks the policies of the current user (see <see cref="IsAuthorizedAsync"/>).
  /// </summary>
  [Inject] protected IAuthorizationService AuthorizationService { get; set; } = default!;

  /// <summary>
  /// Deletion confirmation dialog, set by the page with <c>@ref</c>.
  /// </summary>
  protected ConfirmDialog Dialog { get; set; } = default!;

  /// <summary>
  /// URL the data was loaded for.
  /// </summary>
  protected string? LoadedUri { get; private set; }

  /// <summary>
  /// Whether the data is loaded for the first time, <see cref="LoadingContent"/> shows a spinner instead of it until then.
  /// </summary>
  protected bool IsLoaded { get; private set; }

  [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

  private CancellationTokenSource? loadCancellation;
  private Task loading = Task.CompletedTask;
  private bool isDisposed;

  /// <summary>
  /// Cancels the loading of the data (e.g. when the page is left).
  /// </summary>
  public virtual void Dispose()
  {
    this.isDisposed = true;
    this.loadCancellation?.Cancel();
    GC.SuppressFinalize(this);
  }

  // The route parameters are set before this method is called, both when the page is opened and when the URL is changed.
  /// <inheritdoc/>
  protected override async Task OnParametersSetAsync()
  {
    await this.LoadIfUriChangedAsync();
    await base.OnParametersSetAsync();
  }

  /// <summary>
  /// Loads the data if it isn't loaded for the current URL yet.
  /// </summary>
  protected async Task LoadIfUriChangedAsync()
  {
    string uri = this.NavigationManager.Uri;

    if (uri == this.LoadedUri) return;

    this.LoadedUri = uri;
    await this.ReloadAsync();
  }

  /// <summary>
  /// Loads the page data again (e.g. after an item is deleted). The previous loading (e.g. for the previous filter) is
  /// canceled and finished first, so its slower response can't overwrite the newer data. Nothing is loaded if the page
  /// is already left (e.g. while an item was being deleted).
  /// </summary>
  protected Task ReloadAsync()
  {
    if (this.isDisposed)
      return Task.CompletedTask;

    CancellationTokenSource? previousCancellation = this.loadCancellation;

    previousCancellation?.Cancel();
    this.loadCancellation = new CancellationTokenSource();
    return this.loading = this.LoadAfterAsync(this.loading, previousCancellation, this.loadCancellation.Token);
  }

  /// <summary>
  /// Loads the page data (see <see cref="ReloadAsync"/>, it's the only caller).
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  protected virtual Task LoadAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }

  /// <summary>
  /// Gets the current user (e.g. to check the permissions of the classes).
  /// </summary>
  /// <returns>Current user, or an anonymous one if the authentication state isn't provided.</returns>
  protected async Task<ClaimsPrincipal> GetUserAsync()
  {
    return this.AuthenticationStateTask == null ? new ClaimsPrincipal(new ClaimsIdentity()) : (await this.AuthenticationStateTask).User;
  }

  /// <summary>
  /// Checks whether the current user satisfies the policy (e.g. <c>Permissions.AccessManage</c>, see
  /// <see cref="AuthorizationOptionsExtensions.AddPermissionPolicies"/>).
  /// </summary>
  /// <param name="policyName">Policy name.</param>
  protected async Task<bool> IsAuthorizedAsync(string policyName)
  {
    return (await this.AuthorizationService.AuthorizeAsync(await this.GetUserAsync(), policyName)).Succeeded;
  }

  /// <summary>
  /// Called after an item is deleted, before the page is reloaded or left (e.g. to notify the navigation menu about the
  /// change).
  /// </summary>
  protected virtual Task OnDeletedAsync()
  {
    return Task.CompletedTask;
  }

  /// <summary>
  /// Asks for the confirmation, deletes the item, and reloads the page.
  /// </summary>
  /// <typeparam name="TKey">Key type.</typeparam>
  /// <typeparam name="TDto">DTO type.</typeparam>
  /// <typeparam name="TFilter">Filter type.</typeparam>
  /// <param name="apiClient">API client to delete with.</param>
  /// <param name="id">Item key.</param>
  protected async Task DeleteAsync<TKey, TDto, TFilter>(IApiClient1K<TKey, TDto, TFilter> apiClient, TKey id)
    where TDto : class, IDto
    where TFilter : class, IFilter
  {
    await this.DeleteAsync(() => apiClient.DeleteAsync(id));
  }

  /// <summary>
  /// Asks for the confirmation, deletes the item, and goes to the URL.
  /// </summary>
  /// <typeparam name="TKey">Key type.</typeparam>
  /// <typeparam name="TDto">DTO type.</typeparam>
  /// <typeparam name="TFilter">Filter type.</typeparam>
  /// <param name="apiClient">API client to delete with.</param>
  /// <param name="id">Item key.</param>
  /// <param name="returnUrl">URL to go to after the deletion.</param>
  protected async Task DeleteAsync<TKey, TDto, TFilter>(IApiClient1K<TKey, TDto, TFilter> apiClient, TKey id, string returnUrl)
    where TDto : class, IDto
    where TFilter : class, IFilter
  {
    if (await this.ConfirmAndDeleteAsync(() => apiClient.DeleteAsync(id)))
      this.NavigationManager.NavigateToAdmin(returnUrl);
  }

  /// <summary>
  /// Asks for the confirmation, deletes the item with the function, and reloads the page.
  /// </summary>
  /// <param name="delete">Deletes the item and returns <c>true</c> if succeeded.</param>
  protected async Task DeleteAsync(Func<Task<bool>> delete)
  {
    if (await this.ConfirmAndDeleteAsync(delete))
      await this.ReloadAsync();
  }

  /// <summary>
  /// Asks for the confirmation, deletes the item with the function, and goes to the URL.
  /// </summary>
  /// <param name="delete">Deletes the item and returns <c>true</c> if succeeded.</param>
  /// <param name="returnUrl">URL to go to after the deletion.</param>
  protected async Task DeleteAsync(Func<Task<bool>> delete, string returnUrl)
  {
    if (await this.ConfirmAndDeleteAsync(delete))
      this.NavigationManager.NavigateToAdmin(returnUrl);
  }

  /// <summary>
  /// Asks for the confirmation, deletes the items one by one, and reloads the page.
  /// </summary>
  /// <typeparam name="TItem">Item type.</typeparam>
  /// <param name="items">Items to delete (e.g. the selected rows).</param>
  /// <param name="delete">Deletes an item and returns <c>true</c> if succeeded.</param>
  protected async Task DeleteAsync<TItem>(IReadOnlyCollection<TItem> items, Func<TItem, Task<bool>> delete)
  {
    if (items.Count == 0 || !await this.Dialog.ShowDeleteConfirmationAsync(this.CoreLocalizer, items.Count)) return;

    int succeededCount = await RunAsync(items, delete);

    if (succeededCount != 0)
      await this.OnDeletedAsync();

    this.NotifyBulkActionResult(this.CoreLocalizer["Delete"], succeededCount, items.Count);
    await this.ReloadAsync();
  }

  /// <summary>
  /// Runs the action on the items one by one (without a confirmation) and reloads the page.
  /// </summary>
  /// <typeparam name="TItem">Item type.</typeparam>
  /// <param name="title">Name of the action, the title of the result toast (e.g. "Publish").</param>
  /// <param name="items">Items to run the action on (e.g. the selected rows).</param>
  /// <param name="action">Runs the action on an item and returns <c>true</c> if succeeded.</param>
  protected async Task RunBulkActionAsync<TItem>(string title, IReadOnlyCollection<TItem> items, Func<TItem, Task<bool>> action)
  {
    if (items.Count == 0) return;

    int succeededCount = await RunAsync(items, action);

    this.NotifyBulkActionResult(title, succeededCount, items.Count);
    await this.ReloadAsync();
  }

  private async Task LoadAfterAsync(Task previousLoading, CancellationTokenSource? previousCancellation, CancellationToken cancellationToken)
  {
    // The errors of the previous loading are handled by its caller, so it's only waited for here.
    await Task.WhenAny(previousLoading);
    previousCancellation?.Dispose();

    // An even newer loading is waiting.
    if (cancellationToken.IsCancellationRequested) return;

    try
    {
      await this.LoadAsync(cancellationToken);
      this.IsLoaded = true;
    }

    // The newer loading shows its data.
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
  }

  private async Task<bool> ConfirmAndDeleteAsync(Func<Task<bool>> delete)
  {
    if (!await this.Dialog.ShowDeleteConfirmationAsync(this.CoreLocalizer) || !await delete())
      return false;

    await this.OnDeletedAsync();
    return true;
  }

  // The errors of the failed requests are shown by the API error handler, so here is the total.
  private void NotifyBulkActionResult(string title, int succeededCount, int count)
  {
    this.ToastService.Notify(new ToastMessage {
      Type = succeededCount == count ? ToastType.Success : ToastType.Warning,
      Title = title,
      Message = succeededCount == count ? this.CoreLocalizer["BulkActions.Done", count] : this.CoreLocalizer["BulkActions.PartiallyDone", succeededCount, count]
    });
  }

  // The items are processed one by one, not in parallel: the server changes the related items too (e.g. deletes the
  // objects that are no longer related to anything), so the concurrent requests could conflict.
  private static async Task<int> RunAsync<TItem>(IReadOnlyCollection<TItem> items, Func<TItem, Task<bool>> action)
  {
    int succeededCount = 0;

    foreach (TItem item in items)
      if (await action(item))
        succeededCount++;

    return succeededCount;
  }
}
