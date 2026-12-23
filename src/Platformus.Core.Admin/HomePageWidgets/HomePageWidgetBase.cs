// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Platformus.Core.Admin.HomePageWidgets;

/// <summary>
/// Base component of a home page widget: loads the data once, and is hidden if the user can't see it (e.g. has no
/// permission), so the home page shows only the widgets the user can use.
/// </summary>
public abstract class HomePageWidgetBase : ComponentBase, IDisposable
{
  /// <summary>
  /// Checks the permissions of the user.
  /// </summary>
  [Inject] protected IAuthorizationService AuthorizationService { get; set; } = default!;

  /// <summary>
  /// Whether the data is loaded.
  /// </summary>
  protected bool IsLoaded { get; private set; }

  /// <summary>
  /// Whether the widget is hidden (set by <see cref="LoadAsync"/>, e.g. when the user has no permission).
  /// </summary>
  protected bool IsHidden { get; set; }

  [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

  private readonly CancellationTokenSource loadCancellation = new CancellationTokenSource();

  /// <summary>
  /// Cancels the loading of the data (e.g. when the home page is left).
  /// </summary>
  public virtual void Dispose()
  {
    this.loadCancellation.Cancel();
    GC.SuppressFinalize(this);
  }

  /// <summary>
  /// Loads the data of the widget.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  protected abstract Task LoadAsync(CancellationToken cancellationToken);

  /// <summary>
  /// Gets the current user.
  /// </summary>
  /// <returns>Current user, or an anonymous one if the authentication state isn't provided.</returns>
  protected async Task<ClaimsPrincipal> GetUserAsync()
  {
    return this.AuthenticationStateTask == null ? new ClaimsPrincipal(new ClaimsIdentity()) : (await this.AuthenticationStateTask).User;
  }

  /// <summary>
  /// Checks whether the current user satisfies the policy (e.g. <c>Permissions.ContentView</c>).
  /// </summary>
  /// <param name="policyName">Policy name.</param>
  protected async Task<bool> IsAuthorizedAsync(string policyName)
  {
    return (await this.AuthorizationService.AuthorizeAsync(await this.GetUserAsync(), policyName)).Succeeded;
  }

  /// <inheritdoc/>
  protected override async Task OnInitializedAsync()
  {
    try
    {
      await this.LoadAsync(this.loadCancellation.Token);
      this.IsLoaded = true;
    }

    // The widget isn't shown anymore.
    catch (OperationCanceledException) when (this.loadCancellation.IsCancellationRequested) { }
  }
}
