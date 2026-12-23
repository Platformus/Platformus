// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Platformus.Core.Api.Localization;

/// <summary>
/// Puts the cultures of the database into the request localization options when the app starts (see
/// <see cref="CultureLocalization"/>). The hosted services start after the database is created and installed by the
/// startup code, so the cultures are there.
/// </summary>
public class CultureLocalizationInitializer : IHostedService
{
  private readonly IServiceScopeFactory serviceScopeFactory;
  private readonly CultureLocalization cultureLocalization;

  /// <summary>
  /// Creates the initializer.
  /// </summary>
  public CultureLocalizationInitializer(IServiceScopeFactory serviceScopeFactory, CultureLocalization cultureLocalization)
  {
    this.serviceScopeFactory = serviceScopeFactory;
    this.cultureLocalization = cultureLocalization;
  }

  /// <inheritdoc/>
  public async Task StartAsync(CancellationToken cancellationToken)
  {
    using IServiceScope scope = this.serviceScopeFactory.CreateScope();

    await this.cultureLocalization.UpdateAsync(scope.ServiceProvider.GetRequiredService<DbContext>(), cancellationToken);
  }

  /// <inheritdoc/>
  public Task StopAsync(CancellationToken cancellationToken)
  {
    return Task.CompletedTask;
  }
}
