// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Api.Localization;

/// <summary>
/// Puts the cultures into the request localization options again when they are changed (e.g. a created one), so
/// the sites and the API get the new ones at once (see <see cref="CultureLocalization"/>).
/// </summary>
public class CultureLocalizationEventHandler : IEventHandler
{
  private readonly DbContext dbContext;
  private readonly CultureLocalization cultureLocalization;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public CultureLocalizationEventHandler(DbContext dbContext, CultureLocalization cultureLocalization)
  {
    this.dbContext = dbContext;
    this.cultureLocalization = cultureLocalization;
  }

  /// <inheritdoc/>
  public async Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (@event is not IModelEvent<Culture>) return;

    await this.cultureLocalization.UpdateAsync(this.dbContext, cancellationToken);
  }
}
