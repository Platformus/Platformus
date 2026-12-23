// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Admin.ApiClients.Abstractions;
using Platformus.Core.Admin.Services.Abstractions;
using Platformus.Core.Api.Dto;
using Platformus.Core.Filters;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Caches the cultures for the app lifetime: they are loaded once and shared by all the instances.
/// </summary>
public class CultureCache : ICultureCache
{
  private static IEnumerable<Culture>? cultures;

  private readonly IApiClient1K<string, Culture, CultureFilter> cultureApiClient;

  /// <summary>
  /// Creates the cache.
  /// </summary>
  public CultureCache(IApiClient1K<string, Culture, CultureFilter> cultureApiClient)
  {
    this.cultureApiClient = cultureApiClient;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// If the cultures can't be loaded, they are loaded again on the next call.
  /// </remarks>
  public async Task<IEnumerable<Culture>> GetCulturesAsync()
  {
    if (cultures == null)
      cultures = await this.cultureApiClient.GetAllAsync(sort: "-isdefault,name");

    return cultures!;
  }

  /// <inheritdoc/>
  public void Clear()
  {
    cultures = null;
  }
}
