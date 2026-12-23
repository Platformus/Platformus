// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.JSInterop;
using Platformus.Core.Admin.Services.Abstractions;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Keeps the settings of the user in the local storage of the browser. They aren't sent to the server (as the cookies
/// would be), and they are just not remembered if the storage isn't available (e.g. it's turned off).
/// </summary>
public class LocalStorageService : ILocalStorageService
{
  private readonly IJSRuntime jsRuntime;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public LocalStorageService(IJSRuntime jsRuntime)
  {
    this.jsRuntime = jsRuntime;
  }

  /// <inheritdoc/>
  public async Task<string?> GetAsync(string key)
  {
    try
    {
      return await this.jsRuntime.InvokeAsync<string?>("localStorage.getItem", key);
    }

    catch (JSException)
    {
      return null;
    }
  }

  /// <inheritdoc/>
  public async Task SetAsync(string key, string value)
  {
    try
    {
      await this.jsRuntime.InvokeVoidAsync("localStorage.setItem", key, value);
    }

    catch (JSException)
    {
      // The setting just isn't remembered.
    }
  }
}
